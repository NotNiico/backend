namespace Infrastructure.Services;

using Application.DTOs.Organizations;
using Application.DTOs.Subscriptions;
using Application.Interfaces;
using Application.Subscriptions;
using Application.Time;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Extensions.Logging;

public class SubscriptionService : ISubscriptionService
{
    private readonly ISubscriptionRepository _subscriptions;
    private readonly IPlanRepository _plans;
    private readonly IOrganizationRepository _orgs;
    private readonly ISubscriptionNotifier _notifier;
    private readonly TimeProvider _clock;
    private readonly ILogger<SubscriptionService> _logger;

    public SubscriptionService(
        ISubscriptionRepository subscriptions,
        IPlanRepository plans,
        IOrganizationRepository orgs,
        ISubscriptionNotifier notifier,
        TimeProvider clock,
        ILogger<SubscriptionService> logger)
    {
        _subscriptions = subscriptions;
        _plans = plans;
        _orgs = orgs;
        _notifier = notifier;
        _clock = clock;
        _logger = logger;
    }

    public async Task<Subscription> GetAsync(int organizationId) =>
        await _subscriptions.GetByOrganizationAsync(organizationId)
        ?? throw new InvalidOperationException("La organización no tiene una suscripción.");

    public async Task<SubscriptionDto> GetDetailsAsync(int organizationId)
    {
        var subscription = await GetAsync(organizationId);
        var usage = await _subscriptions.GetUsageAsync(organizationId);
        var events = await _subscriptions.GetEventsAsync(subscription.Id);
        var planAfterTrial = subscription.Status == SubscriptionStatus.Trial
            ? PlanChange.EntryPlan(await _plans.GetAllAsync(includeInactive: false))
            : null;
        return SubscriptionDto.Build(subscription, usage, events, planAfterTrial);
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

    public async Task RunLifecycleAsync()
    {
        var subscriptions = (await _subscriptions.GetAllAsync())
            .Where(s => s.Status is SubscriptionStatus.Trial or SubscriptionStatus.Active)
            .ToList();

        foreach (var subscription in subscriptions)
        {
            try
            {
                await RunLifecycleForAsync(subscription);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falló el ciclo de vida de la suscripción de la organización {OrganizationId}.",
                    subscription.OrganizationId);
            }
        }
    }

    private async Task RunLifecycleForAsync(Subscription subscription)
    {
        var now = _clock.UtcNow();
        var step = SubscriptionSchedule.NextStep(subscription, now, await TrialEndingNotifiedAsync(subscription, now));

        switch (step)
        {
            case LifecycleStep.NotifyTrialEnding:
                await NotifyTrialEndingAsync(subscription);
                break;
            case LifecycleStep.EndTrial:
                await EndTrialAsync(subscription, now);
                break;
            case LifecycleStep.RenewPeriod:
                while (subscription.CurrentPeriodEnd <= now)
                {
                    var next = SubscriptionSchedule.NextPeriodEnd(subscription.CurrentPeriodStart, subscription.CurrentPeriodEnd);
                    subscription.CurrentPeriodStart = subscription.CurrentPeriodEnd;
                    subscription.CurrentPeriodEnd = next;
                }
                await _subscriptions.SaveAsync(subscription,
                    Event(SubscriptionEventKind.Renewed, null, subscription.PlanId, null, "Renovación automática"));
                break;
            default:
                return;
        }

        _logger.LogInformation("Suscripción de la organización {OrganizationId}: {Step}.", subscription.OrganizationId, step);
    }

    private async Task NotifyTrialEndingAsync(Subscription subscription)
    {
        var org = await _orgs.GetByIdAsync(subscription.OrganizationId);
        var nextPlan = PlanChange.EntryPlan(await _plans.GetAllAsync(includeInactive: false));
        if (org is null || nextPlan is null) return;

        await _subscriptions.SaveAsync(subscription,
            Event(SubscriptionEventKind.TrialEndingNotified, null, nextPlan.Id, null));
        await _notifier.TrialEndingAsync(org, subscription.Plan, nextPlan,
            subscription.TrialEndsAt ?? subscription.CurrentPeriodEnd,
            await _subscriptions.GetUsageAsync(subscription.OrganizationId));
    }

    private async Task EndTrialAsync(Subscription subscription, DateTime now)
    {
        var org = await _orgs.GetByIdAsync(subscription.OrganizationId);
        var nextPlan = PlanChange.EntryPlan(await _plans.GetAllAsync(includeInactive: false));
        if (org is null) return;
        if (nextPlan is null)
        {
            _logger.LogWarning("Terminó la prueba de la organización {OrganizationId} pero no hay ningún plan pago para pasarla.",
                subscription.OrganizationId);
            return;
        }

        var trialPlan = subscription.Plan;
        subscription.PlanId = nextPlan.Id;
        subscription.Plan = nextPlan;
        subscription.Status = SubscriptionStatus.Active;
        subscription.CurrentPeriodStart = now;
        subscription.CurrentPeriodEnd = SubscriptionSchedule.FirstPeriodEnd(now);
        subscription.IsComplimentary = false;
        subscription.CustomMonthlyPrice = null;

        await _subscriptions.SaveAsync(subscription,
            Event(SubscriptionEventKind.PlanChanged, trialPlan.Id, nextPlan.Id, null, "Terminó la prueba"));
        await _notifier.TrialEndedAsync(org, trialPlan, nextPlan,
            await _subscriptions.GetUsageAsync(subscription.OrganizationId));
    }

    private async Task<bool> TrialEndingNotifiedAsync(Subscription subscription, DateTime now)
    {
        if (subscription is not { Status: SubscriptionStatus.Trial, TrialEndsAt: DateTime trialEndsAt }) return false;
        if (!SubscriptionSchedule.TrialEndingSoon(trialEndsAt, now)) return false;

        return await _subscriptions.HasEventSinceAsync(subscription.Id, SubscriptionEventKind.TrialEndingNotified,
            trialEndsAt.AddDays(-SubscriptionSchedule.TrialNoticeDays));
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
