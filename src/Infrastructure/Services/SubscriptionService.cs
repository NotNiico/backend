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
    private readonly IPlanRepository _plans;
    private readonly IOrganizationRepository _orgs;
    private readonly TimeProvider _clock;

    public SubscriptionService(
        ISubscriptionRepository subscriptions,
        IPlanRepository plans,
        IOrganizationRepository orgs,
        TimeProvider clock)
    {
        _subscriptions = subscriptions;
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
        return SubscriptionDto.Build(subscription, usage, events);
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

    public async Task<int> CreateOrganizationAsync(CreateOrganizationDto dto, int? planId, int createdByUserId)
    {
        var plan = await ActivePlanAsync(planId);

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
            Event(SubscriptionEventKind.Created, null, plan.Id, createdByUserId));
    }

    public async Task<Subscription> AssignPlanAsync(int organizationId, PlanAssignment assignment, int byUserId)
    {
        var subscription = await GetAsync(organizationId);
        if (subscription.Status == SubscriptionStatus.Cancelled)
            throw new InvalidOperationException("La organización está desactivada.");

        var plan = await ActivePlanAsync(assignment.PlanId);
        if (plan.TrialDays is not null)
            throw new InvalidOperationException("La prueba solo se asigna al crear la organización.");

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

        var kind = fromPlanId == plan.Id ? SubscriptionEventKind.Renewed : SubscriptionEventKind.PlanChanged;
        await _subscriptions.SaveAsync(subscription,
            Event(kind, fromPlanId, plan.Id, byUserId, assignment.IsComplimentary ? "Cortesía" : null));
        return subscription;
    }

    public async Task CancelOnDeactivateAsync(int organizationId, int byUserId)
    {
        var subscription = await _subscriptions.GetByOrganizationAsync(organizationId);
        if (subscription is null || subscription.Status == SubscriptionStatus.Cancelled) return;

        subscription.Status = SubscriptionStatus.Cancelled;
        subscription.PendingPlanId = null;
        subscription.CancelAtPeriodEnd = false;
        await _subscriptions.SaveAsync(subscription,
            Event(SubscriptionEventKind.Cancelled, null, null, byUserId, "Organización desactivada"));
    }

    private async Task<Plan> ActivePlanAsync(int? planId)
    {
        var plan = planId is int id ? await _plans.GetByIdAsync(id) : await _plans.GetByCodeAsync(Plan.DemoCode);
        if (plan is null || !plan.IsActive)
            throw new InvalidOperationException("El plan elegido no existe o ya no se ofrece.");
        return plan;
    }

    private static SubscriptionEvent Event(
        SubscriptionEventKind kind, int? fromPlanId, int? toPlanId, int? byUserId, string? note = null) =>
        new()
        {
            Kind = kind,
            FromPlanId = fromPlanId,
            ToPlanId = toPlanId,
            CreatedByUserId = byUserId,
            Note = note
        };
}
