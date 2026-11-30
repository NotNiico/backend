namespace Infrastructure.Services;

using Application.DTOs.Organizations;
using Application.DTOs.Subscriptions;
using Application.Interfaces;
using Application.Subscriptions;
using Application.Time;
using Domain.Entities;
using Domain.Enums;

public class SubscriptionService : ISubscriptionService
{
    private readonly ISubscriptionRepository _subscriptions;
    private readonly ISubscriptionInvoiceRepository _invoices;
    private readonly IPlanRepository _plans;
    private readonly IOrganizationRepository _orgs;
    private readonly TimeProvider _clock;

    public SubscriptionService(
        ISubscriptionRepository subscriptions,
        ISubscriptionInvoiceRepository invoices,
        IPlanRepository plans,
        IOrganizationRepository orgs,
        TimeProvider clock)
    {
        _subscriptions = subscriptions;
        _invoices = invoices;
        _plans = plans;
        _orgs = orgs;
        _clock = clock;
    }

    public async Task<Subscription> GetAsync(int organizationId) =>
        await _subscriptions.GetByOrganizationAsync(organizationId)
        ?? throw new InvalidOperationException("La organización no tiene una suscripción.");

    public async Task<SubscriptionDto> GetDetailsAsync(int organizationId)
    {
        var subscription = await GetAsync(organizationId);
        var usage = await _subscriptions.GetUsageAsync(organizationId);
        var events = await _subscriptions.GetEventsAsync(subscription.Id);
        var pending = await _invoices.GetPendingAsync(subscription.Id);
        var planAfterTrial = subscription.Status == SubscriptionStatus.Trial
            ? PlanChange.EntryPlan(await _plans.GetAllAsync(includeInactive: false))
            : null;
        return SubscriptionDto.Build(subscription, usage, events, planAfterTrial, pending);
    }

    public async Task<SubscriptionStatusDto?> GetStatusAsync(int organizationId)
    {
        var subscription = await _subscriptions.GetByOrganizationAsync(organizationId);
        if (subscription is null) return null;

        var pending = subscription.Status == SubscriptionStatus.PastDue
            ? await _invoices.GetPendingAsync(subscription.Id)
            : null;
        return SubscriptionStatusDto.From(subscription, pending);
    }

    public async Task<IReadOnlyDictionary<int, Subscription>> GetAllByOrganizationAsync() =>
        (await _subscriptions.GetAllAsync()).ToDictionary(s => s.OrganizationId);

    public async Task<SubscriptionCapabilities> GetAccessAsync(int organizationId)
    {
        var org = await _orgs.GetByIdAsync(organizationId)
            ?? throw new InvalidOperationException("Organización no encontrada.");
        return SubscriptionAccess.Resolve(org, await GetAsync(organizationId));
    }

    public async Task<string?> CheckLimitAsync(int organizationId, PlanLimit limit)
    {
        var subscription = await GetAsync(organizationId);
        return PlanLimits.Check(subscription.Plan, limit, await _subscriptions.GetUsageAsync(organizationId));
    }

    public async Task<int> CreateOrganizationAsync(CreateOrganizationDto dto, int? planId, int? createdByUserId, string? note = null, bool enablePlanCheckin = false)
    {
        var plan = await ActivePlanAsync(planId);

        if (enablePlanCheckin)
            dto.CheckinEnabled = plan.CheckinEnabled;

        if (PlanLimits.CheckFeatures(plan, false, dto.CoworkingPublicEnabled, false, dto.CheckinEnabled) is string error)
            throw new InvalidOperationException(error);

        var now = _clock.UtcNow();
        var subscription = new Subscription { PlanId = plan.Id, Plan = plan, CurrentPeriodStart = now };

        if (plan.TrialDays is int days)
        {
            subscription.Status = SubscriptionStatus.Trial;
            subscription.TrialEndsAt = SubscriptionSchedule.TrialEnd(now, days);
            subscription.CurrentPeriodEnd = subscription.TrialEndsAt.Value;
        }
        else
        {
            subscription.Status = SubscriptionStatus.Active;
            subscription.CurrentPeriodEnd = SubscriptionSchedule.FirstPeriodEnd(now);
        }

        return await _orgs.CreateAsync(dto, subscription,
            SubscriptionEvents.Of(SubscriptionEventKind.Created, null, plan.Id, createdByUserId, note));
    }

    public async Task<Subscription> AssignPlanAsync(int organizationId, PlanAssignment assignment, int byUserId)
    {
        var subscription = await GetAsync(organizationId);
        if (subscription.Status == SubscriptionStatus.Cancelled && !(await _orgs.GetByIdAsync(organizationId))!.IsActive)
            throw new InvalidOperationException("La organización está desactivada.");

        var plan = await ActivePlanAsync(assignment.PlanId);
        if (plan.TrialDays is not null)
            throw new InvalidOperationException("La prueba solo se asigna al crear la organización.");

        if (await _invoices.GetPendingAsync(subscription.Id) is { } pending)
            await _invoices.VoidAsync(pending.Id);

        var now = _clock.UtcNow();
        var fromPlanId = subscription.PlanId;
        subscription.PlanId = plan.Id;
        subscription.Plan = plan;
        subscription.Status = SubscriptionStatus.Active;
        subscription.CurrentPeriodStart = now;
        subscription.CurrentPeriodEnd = SubscriptionSchedule.FirstPeriodEnd(now);
        subscription.PendingPlanId = null;
        subscription.CancelAtPeriodEnd = false;
        subscription.IsComplimentary = assignment.IsComplimentary;
        subscription.CustomMonthlyPrice = assignment.CustomMonthlyPrice;
        subscription.SuspendedAt = null;
        subscription.SuspensionReason = null;

        var kind = fromPlanId == plan.Id ? SubscriptionEventKind.Renewed : SubscriptionEventKind.PlanChanged;
        await _subscriptions.SaveAsync(subscription,
            SubscriptionEvents.Of(kind, fromPlanId, plan.Id, byUserId, assignment.IsComplimentary ? "Cortesía" : "Asignado por Optimeet"));
        return subscription;
    }

    public async Task CancelOnDeactivateAsync(int organizationId, int byUserId)
    {
        var subscription = await _subscriptions.GetByOrganizationAsync(organizationId);
        if (subscription is null) return;

        if (await _invoices.GetPendingAsync(subscription.Id) is { } pending)
            await _invoices.VoidAsync(pending.Id);

        subscription.Status = SubscriptionStatus.Cancelled;
        subscription.PendingPlanId = null;
        subscription.CancelAtPeriodEnd = false;
        subscription.CardBrand = null;
        subscription.CardLast4 = null;
        subscription.CardToken = null;
        await _subscriptions.SaveAsync(subscription,
            SubscriptionEvents.Of(SubscriptionEventKind.Cancelled, null, null, byUserId, "Organización desactivada"));
    }

    private async Task<Plan> ActivePlanAsync(int? planId)
    {
        var plan = planId is int id ? await _plans.GetByIdAsync(id) : await _plans.GetByCodeAsync(Plan.DemoCode);
        if (plan is null || !plan.IsActive)
            throw new InvalidOperationException("El plan elegido no existe o ya no se ofrece.");
        return plan;
    }
}
