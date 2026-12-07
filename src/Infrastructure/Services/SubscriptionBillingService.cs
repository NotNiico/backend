namespace Infrastructure.Services;

using Application.Interfaces;
using Application.Payments;
using Application.Subscriptions;
using Application.Time;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

public class SubscriptionBillingService : ISubscriptionBillingService
{
    public const string InvoicePrefix = "SUB";

    private const string NoCard = "Para pagar hace falta cargar una tarjeta.";
    private const string ManagedByOptimeet = "El plan de tu organización lo administra Optimeet. Para cambiarlo, escribí a soporte.";

    private readonly ISubscriptionRepository _subscriptions;
    private readonly ISubscriptionInvoiceRepository _invoices;
    private readonly IPlanRepository _plans;
    private readonly IOrganizationRepository _orgs;
    private readonly IPaymentGateway _gateway;
    private readonly ISubscriptionNotifier _notifier;
    private readonly TimeProvider _clock;
    private readonly ILogger<SubscriptionBillingService> _logger;

    public SubscriptionBillingService(
        ISubscriptionRepository subscriptions,
        ISubscriptionInvoiceRepository invoices,
        IPlanRepository plans,
        IOrganizationRepository orgs,
        IPaymentGateway gateway,
        ISubscriptionNotifier notifier,
        TimeProvider clock,
        ILogger<SubscriptionBillingService> logger)
    {
        _subscriptions = subscriptions;
        _invoices = invoices;
        _plans = plans;
        _orgs = orgs;
        _gateway = gateway;
        _notifier = notifier;
        _clock = clock;
        _logger = logger;
    }

    public async Task PayAsync(int organizationId, int? planId, CardInput? card)
    {
        var (org, subscription) = await LoadAsync(organizationId);
        await WithCardAsync(subscription, card, () => PayWithSavedCardAsync(org, subscription, planId));
    }

    private async Task PayWithSavedCardAsync(Organization org, Subscription subscription, int? planId)
    {
        switch (subscription.Status)
        {
            case SubscriptionStatus.PastDue:
                var pending = await _invoices.GetPendingAsync(subscription.Id)
                    ?? throw new InvalidOperationException("No hay ninguna factura pendiente.");
                await ChargeOrThrowAsync(org, subscription, pending, voidOnFailure: false);
                return;

            case SubscriptionStatus.Active:
                throw new InvalidOperationException("La suscripción está al día: no hay nada para pagar.");

            default:
                var plan = await PlanToActivateAsync(subscription, planId);
                await ActivateAsync(org, subscription, plan);
                return;
        }
    }

    public async Task ChangePlanAsync(int organizationId, int planId, CardInput? card, int byUserId)
    {
        var (org, subscription) = await LoadAsync(organizationId);
        if (subscription.IsComplimentary) throw new InvalidOperationException(ManagedByOptimeet);

        var plan = await PaidPlanAsync(planId);
        if (subscription.Status == SubscriptionStatus.PastDue)
            throw new InvalidOperationException("Hay una factura pendiente: hace falta pagarla antes de cambiar de plan.");

        await WithCardAsync(subscription, card, () => subscription.Status == SubscriptionStatus.Active
            ? ChangeActivePlanAsync(org, subscription, plan, byUserId)
            : ActivateAsync(org, subscription, plan));
    }

    private async Task WithCardAsync(Subscription subscription, CardInput? card, Func<Task> charge)
    {
        if (card is null)
        {
            await charge();
            return;
        }

        var previous = (subscription.CardBrand, subscription.CardLast4, subscription.CardToken);
        await SaveCardAsync(subscription, card);
        try
        {
            await charge();
        }
        catch (InvalidOperationException)
        {
            (subscription.CardBrand, subscription.CardLast4, subscription.CardToken) = previous;
            await _subscriptions.SaveAsync(subscription, null);
            throw;
        }
    }

    public async Task UpdateCardAsync(int organizationId, CardInput card)
    {
        var (org, subscription) = await LoadAsync(organizationId);
        await SaveCardAsync(subscription, card);

        if (subscription.Status == SubscriptionStatus.PastDue && await _invoices.GetPendingAsync(subscription.Id) is { } pending)
            await ChargeOrThrowAsync(org, subscription, pending, voidOnFailure: false);
    }

    public async Task SetCancellationAsync(int organizationId, bool cancel, int byUserId)
    {
        var (org, subscription) = await LoadAsync(organizationId);
        if (subscription.IsComplimentary) throw new InvalidOperationException(ManagedByOptimeet);
        if (subscription.Status != SubscriptionStatus.Active)
            throw new InvalidOperationException("Solo se puede cancelar una suscripción al día.");
        if (subscription.CancelAtPeriodEnd == cancel) return;

        subscription.CancelAtPeriodEnd = cancel;
        if (cancel) subscription.PendingPlanId = null;

        await _subscriptions.SaveAsync(subscription, cancel
            ? SubscriptionEvents.Of(SubscriptionEventKind.Cancelled, subscription.PlanId, null, byUserId, "Programada para el fin del período")
            : SubscriptionEvents.Of(SubscriptionEventKind.Reactivated, null, subscription.PlanId, byUserId, "Se deshizo la cancelación"));

        if (cancel) await _notifier.CancellationScheduledAsync(org, subscription.CurrentPeriodEnd);
    }

    public async Task MarkPaidAsync(int invoiceId, int byUserId)
    {
        var invoice = await _invoices.GetByIdAsync(invoiceId)
            ?? throw new InvalidOperationException("Factura no encontrada.");
        if (invoice.Status != InvoiceStatus.Pending)
            throw new InvalidOperationException("La factura no está pendiente.");

        var (org, subscription) = await LoadAsync(invoice.OrganizationId);

        invoice.Status = InvoiceStatus.Paid;
        invoice.PaidAt = _clock.UtcNow();
        invoice.PaidOutOfBand = true;
        invoice.MarkedPaidByUserId = byUserId;
        if (!await _invoices.MarkPaidAsync(invoice)) return;

        await SettleAsync(org, subscription, invoice, byUserId);
    }

    public Task<IEnumerable<SubscriptionInvoice>> GetInvoicesAsync(int organizationId) =>
        _invoices.GetByOrganizationAsync(organizationId);

    public Task<IEnumerable<SubscriptionInvoice>> GetAllInvoicesAsync(DateTime fromUtc, DateTime toUtc) =>
        _invoices.GetAllAsync(fromUtc, toUtc);

    public async Task RunLifecycleAsync()
    {
        var subscriptions = (await _subscriptions.GetAllAsync())
            .Where(s => s.Status is SubscriptionStatus.Trial or SubscriptionStatus.Active or SubscriptionStatus.PastDue)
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
        var pending = subscription.Status == SubscriptionStatus.PastDue
            ? await _invoices.GetPendingAsync(subscription.Id)
            : null;
        var step = SubscriptionSchedule.NextStep(subscription, pending, now, await TrialEndingNotifiedAsync(subscription, now));
        if (step == LifecycleStep.None) return;

        var org = await _orgs.GetByIdAsync(subscription.OrganizationId);
        if (org is null || !org.IsActive) return;

        switch (step)
        {
            case LifecycleStep.NotifyTrialEnding:
                await NotifyTrialEndingAsync(org, subscription);
                break;
            case LifecycleStep.EndTrial:
                await EndTrialAsync(org, subscription, now);
                break;
            case LifecycleStep.RenewComplimentary:
                AdvancePeriod(subscription, now);
                await _subscriptions.SaveAsync(subscription,
                    SubscriptionEvents.Of(SubscriptionEventKind.Renewed, null, subscription.PlanId, null, "Cortesía"));
                break;
            case LifecycleStep.ChargeRenewal:
                await ChargeRenewalAsync(org, subscription);
                break;
            case LifecycleStep.RetryPayment:
                await AttemptAsync(org, subscription, pending!);
                break;
            case LifecycleStep.Suspend:
                subscription.Status = SubscriptionStatus.Suspended;
                subscription.SuspendedAt = now;
                subscription.SuspensionReason = SuspensionReason.PaymentFailed;
                await _subscriptions.SaveAsync(subscription,
                    SubscriptionEvents.Of(SubscriptionEventKind.Suspended, null, subscription.PlanId, null, "Factura impaga"));
                await _notifier.SuspendedAsync(org, subscription.Plan.Name);
                break;
            case LifecycleStep.ApplyCancellation:
                subscription.Status = SubscriptionStatus.Cancelled;
                subscription.CancelAtPeriodEnd = false;
                await _subscriptions.SaveAsync(subscription,
                    SubscriptionEvents.Of(SubscriptionEventKind.Cancelled, subscription.PlanId, null, null, "Fin del período"));
                break;
        }

        _logger.LogInformation("Suscripción de la organización {OrganizationId}: {Step}.", subscription.OrganizationId, step);
    }

    private async Task NotifyTrialEndingAsync(Organization org, Subscription subscription)
    {
        var nextPlan = PlanChange.EntryPlan(await _plans.GetAllAsync(includeInactive: false));
        if (nextPlan is null) return;

        await _subscriptions.SaveAsync(subscription,
            SubscriptionEvents.Of(SubscriptionEventKind.TrialEndingNotified, null, nextPlan.Id, null));
        await _notifier.TrialEndingAsync(org, subscription.Plan, nextPlan,
            subscription.TrialEndsAt ?? subscription.CurrentPeriodEnd,
            await _subscriptions.GetUsageAsync(subscription.OrganizationId));
    }

    private async Task EndTrialAsync(Organization org, Subscription subscription, DateTime now)
    {
        var nextPlan = PlanChange.EntryPlan(await _plans.GetAllAsync(includeInactive: false));
        if (nextPlan is null)
        {
            _logger.LogWarning("Terminó la prueba de la organización {OrganizationId} pero no hay ningún plan pago para pasarla.",
                subscription.OrganizationId);
            return;
        }

        var trialPlan = subscription.Plan;
        subscription.PlanId = nextPlan.Id;
        subscription.Plan = nextPlan;
        subscription.Status = SubscriptionStatus.PastDue;
        subscription.CurrentPeriodStart = now;
        subscription.CurrentPeriodEnd = SubscriptionSchedule.FirstPeriodEnd(now);
        subscription.IsComplimentary = false;
        subscription.CustomMonthlyPrice = null;

        await _subscriptions.SaveAsync(subscription,
            SubscriptionEvents.Of(SubscriptionEventKind.PlanChanged, trialPlan.Id, nextPlan.Id, null, "Terminó la prueba"));

        var invoice = NewInvoice(subscription, nextPlan, InvoiceKind.Activation,
            subscription.CurrentPeriodStart, subscription.CurrentPeriodEnd, nextPlan.MonthlyPrice, now);
        await _invoices.CreateAsync(invoice);

        if (subscription.CardToken is not null && await TryChargeAsync(subscription, invoice))
        {
            await SettleAsync(org, subscription, invoice, null);
            return;
        }

        await _notifier.TrialEndedAsync(org, trialPlan, nextPlan,
            await _subscriptions.GetUsageAsync(subscription.OrganizationId),
            SubscriptionSchedule.SuspendsAt(invoice.DueAt));
    }

    private async Task ChargeRenewalAsync(Organization org, Subscription subscription)
    {
        var now = _clock.UtcNow();
        var nextPlan = subscription.PendingPlan ?? subscription.Plan;
        var planChanges = nextPlan.Id != subscription.PlanId;
        var price = planChanges ? nextPlan.MonthlyPrice : SubscriptionPricing.EffectivePrice(subscription);
        var periodStart = subscription.CurrentPeriodEnd;
        var periodEnd = SubscriptionSchedule.NextPeriodEnd(subscription.CurrentPeriodStart, subscription.CurrentPeriodEnd);

        var invoice = NewInvoice(subscription, nextPlan, InvoiceKind.Renewal, periodStart, periodEnd, price, periodStart);
        try
        {
            await _invoices.CreateAsync(invoice);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return;
        }

        var fromPlanId = subscription.PlanId;
        if (planChanges)
        {
            subscription.CustomMonthlyPrice = null;
            subscription.PlanId = nextPlan.Id;
            subscription.Plan = nextPlan;
        }
        subscription.PendingPlanId = null;
        subscription.PendingPlan = null;
        subscription.CurrentPeriodStart = periodStart;
        subscription.CurrentPeriodEnd = periodEnd;
        subscription.Status = SubscriptionStatus.PastDue;
        await _subscriptions.SaveAsync(subscription, planChanges
            ? SubscriptionEvents.Of(SubscriptionEventKind.PlanChanged, fromPlanId, nextPlan.Id, null, "Cambio programado")
            : null);

        if (invoice.Amount == 0)
        {
            await MarkFreeAsync(invoice, now);
            await SettleAsync(org, subscription, invoice, null);
            return;
        }

        await AttemptAsync(org, subscription, invoice);
    }

    private async Task AttemptAsync(Organization org, Subscription subscription, SubscriptionInvoice invoice)
    {
        if (subscription.CardToken is not null && await TryChargeAsync(subscription, invoice))
        {
            await SettleAsync(org, subscription, invoice, null);
            return;
        }

        await _subscriptions.SaveAsync(subscription,
            SubscriptionEvents.Of(SubscriptionEventKind.PaymentFailed, null, invoice.PlanId, null, invoice.Number));
        invoice.PlanName ??= subscription.Plan.Name;
        await _notifier.PaymentFailedAsync(org, invoice,
            invoice.StatusDetail is string detail ? SimulatedCardRules.MessageFor(detail) : NoCard,
            subscription.CardToken is not null && SubscriptionSchedule.NextRetryAt(invoice.DueAt, invoice.AttemptCount) is not null);
    }

    private async Task ChangeActivePlanAsync(Organization org, Subscription subscription, Plan plan, int byUserId)
    {
        if (plan.Id == subscription.PlanId)
        {
            if (subscription.PendingPlanId is null)
                throw new InvalidOperationException("La organización ya tiene ese plan.");

            subscription.PendingPlanId = null;
            await _subscriptions.SaveAsync(subscription,
                SubscriptionEvents.Of(SubscriptionEventKind.PlanScheduled, null, plan.Id, byUserId, "Se deshizo el cambio programado"));
            return;
        }

        var now = _clock.UtcNow();
        var currentPrice = SubscriptionPricing.EffectivePrice(subscription);

        if (plan.MonthlyPrice <= currentPrice)
        {
            subscription.PendingPlanId = plan.Id;
            subscription.CancelAtPeriodEnd = false;
            await _subscriptions.SaveAsync(subscription,
                SubscriptionEvents.Of(SubscriptionEventKind.PlanScheduled, subscription.PlanId, plan.Id, byUserId));
            await _notifier.PlanScheduledAsync(org, subscription.Plan, plan, subscription.CurrentPeriodEnd);
            return;
        }

        var amount = SubscriptionPricing.Prorate(currentPrice, plan.MonthlyPrice,
            subscription.CurrentPeriodStart, subscription.CurrentPeriodEnd, now);

        if (amount == 0)
        {
            await SwitchPlanAsync(org, subscription, plan, 0, byUserId);
            return;
        }

        if (subscription.CardToken is null) throw new InvalidOperationException(NoCard);

        var invoice = NewInvoice(subscription, plan, InvoiceKind.Upgrade, now, subscription.CurrentPeriodEnd, amount, now);
        await _invoices.CreateAsync(invoice);
        if (!await TryChargeAsync(subscription, invoice))
        {
            await _invoices.VoidAsync(invoice.Id);
            throw new InvalidOperationException(FailureMessage(invoice));
        }

        await SwitchPlanAsync(org, subscription, plan, amount, byUserId);
    }

    private async Task SwitchPlanAsync(Organization org, Subscription subscription, Plan plan, decimal charged, int? byUserId)
    {
        var from = subscription.Plan;
        subscription.PlanId = plan.Id;
        subscription.Plan = plan;
        subscription.PendingPlanId = null;
        subscription.CustomMonthlyPrice = null;
        await _subscriptions.SaveAsync(subscription,
            SubscriptionEvents.Of(SubscriptionEventKind.PlanChanged, from.Id, plan.Id, byUserId));
        await _notifier.PlanChangedAsync(org, from, plan, charged);
    }

    private async Task ActivateAsync(Organization org, Subscription subscription, Plan plan)
    {
        if (subscription.CardToken is null) throw new InvalidOperationException(NoCard);

        if (await _invoices.GetPendingAsync(subscription.Id) is { } stale)
            await _invoices.VoidAsync(stale.Id);

        var now = _clock.UtcNow();
        var price = plan.Id == subscription.PlanId ? SubscriptionPricing.EffectivePrice(subscription) : plan.MonthlyPrice;
        var invoice = NewInvoice(subscription, plan, InvoiceKind.Activation, now, SubscriptionSchedule.FirstPeriodEnd(now), price, now);
        await _invoices.CreateAsync(invoice);

        if (invoice.Amount == 0)
            await MarkFreeAsync(invoice, now);
        else if (!await TryChargeAsync(subscription, invoice))
        {
            await _invoices.VoidAsync(invoice.Id);
            throw new InvalidOperationException(FailureMessage(invoice));
        }

        await SettleAsync(org, subscription, invoice, null);
    }

    private async Task ChargeOrThrowAsync(Organization org, Subscription subscription, SubscriptionInvoice invoice, bool voidOnFailure)
    {
        if (subscription.CardToken is null) throw new InvalidOperationException(NoCard);

        if (!await TryChargeAsync(subscription, invoice))
        {
            if (voidOnFailure) await _invoices.VoidAsync(invoice.Id);
            throw new InvalidOperationException(FailureMessage(invoice));
        }

        await SettleAsync(org, subscription, invoice, null);
    }

    private async Task<bool> TryChargeAsync(Subscription subscription, SubscriptionInvoice invoice)
    {
        var result = await _gateway.ChargeSavedCardAsync(invoice.Amount, invoice.Currency, subscription.CardToken!);
        invoice.AttemptCount++;
        invoice.StatusDetail = result.StatusDetail;
        invoice.CardBrand = subscription.CardBrand;
        invoice.CardLast4 = subscription.CardLast4;

        if (!result.Approved)
        {
            await _invoices.RecordFailedAttemptAsync(invoice);
            return false;
        }

        invoice.Status = InvoiceStatus.Paid;
        invoice.ProviderPaymentId = result.ProviderPaymentId;
        invoice.PaidAt = _clock.UtcNow();
        return await _invoices.MarkPaidAsync(invoice);
    }

    private async Task MarkFreeAsync(SubscriptionInvoice invoice, DateTime now)
    {
        invoice.Status = InvoiceStatus.Paid;
        invoice.PaidAt = now;
        await _invoices.MarkPaidAsync(invoice);
    }

    private async Task SettleAsync(Organization org, Subscription subscription, SubscriptionInvoice invoice, int? byUserId)
    {
        var now = _clock.UtcNow();
        var from = subscription.Plan;
        var plan = invoice.PlanId == from.Id ? from : (await _plans.GetByIdAsync(invoice.PlanId))!;
        var wasBlocked = subscription.Status is SubscriptionStatus.Suspended or SubscriptionStatus.Cancelled;

        if (invoice.Kind == InvoiceKind.Activation)
        {
            if (plan.Id != from.Id) subscription.CustomMonthlyPrice = null;
            subscription.CurrentPeriodStart = invoice.PeriodStart;
            subscription.CurrentPeriodEnd = invoice.PeriodEnd;
            subscription.PendingPlanId = null;
            subscription.CancelAtPeriodEnd = false;
        }

        if (subscription.CurrentPeriodEnd <= now)
        {
            subscription.CurrentPeriodStart = now;
            subscription.CurrentPeriodEnd = SubscriptionSchedule.FirstPeriodEnd(now);
        }

        subscription.PlanId = plan.Id;
        subscription.Plan = plan;
        subscription.Status = SubscriptionStatus.Active;
        subscription.SuspendedAt = null;
        subscription.SuspensionReason = null;

        var change = plan.Id != from.Id
            ? SubscriptionEvents.Of(SubscriptionEventKind.PlanChanged, from.Id, plan.Id, byUserId, invoice.Number)
            : SubscriptionEvents.Of(wasBlocked ? SubscriptionEventKind.Reactivated : SubscriptionEventKind.Renewed,
                null, plan.Id, byUserId, invoice.Number);
        await _subscriptions.SaveAsync(subscription, change);

        invoice.PlanName = plan.Name;
        await _notifier.PaymentReceivedAsync(org, invoice);
    }

    private async Task SaveCardAsync(Subscription subscription, CardInput card)
    {
        var saved = await _gateway.SaveCardAsync(card);
        subscription.CardBrand = saved.Brand;
        subscription.CardLast4 = saved.Last4;
        subscription.CardToken = saved.Token;
        await _subscriptions.SaveAsync(subscription, null);
    }

    private static void AdvancePeriod(Subscription subscription, DateTime now)
    {
        while (subscription.CurrentPeriodEnd <= now)
        {
            var next = SubscriptionSchedule.NextPeriodEnd(subscription.CurrentPeriodStart, subscription.CurrentPeriodEnd);
            subscription.CurrentPeriodStart = subscription.CurrentPeriodEnd;
            subscription.CurrentPeriodEnd = next;
        }
    }

    private SubscriptionInvoice NewInvoice(
        Subscription subscription, Plan plan, InvoiceKind kind, DateTime start, DateTime end, decimal amount, DateTime dueAt) =>
        new()
        {
            SubscriptionId = subscription.Id,
            OrganizationId = subscription.OrganizationId,
            Number = OperationId.New(_clock.UtcNow(), InvoicePrefix),
            PlanId = plan.Id,
            PlanName = plan.Name,
            Kind = kind,
            PeriodStart = start,
            PeriodEnd = end,
            Amount = amount,
            Status = InvoiceStatus.Pending,
            DueAt = dueAt
        };

    private static string FailureMessage(SubscriptionInvoice invoice) =>
        invoice.StatusDetail is string detail && SimulatedCardRules.MessageFor(detail) is string message
            ? message
            : "No se pudo procesar el pago.";

    private async Task<Plan> PlanToActivateAsync(Subscription subscription, int? planId)
    {
        if (planId is int id) return await PaidPlanAsync(id);
        if (subscription.Plan.TrialDays is null && subscription.Plan.IsActive) return subscription.Plan;
        throw new InvalidOperationException("Elegí el plan que querés contratar.");
    }

    private async Task<Plan> PaidPlanAsync(int planId)
    {
        var plan = await _plans.GetByIdAsync(planId);
        if (plan is null || !plan.IsActive || plan.TrialDays is not null)
            throw new InvalidOperationException("El plan elegido no existe o ya no se ofrece.");
        return plan;
    }

    private async Task<(Organization, Subscription)> LoadAsync(int organizationId)
    {
        var org = await _orgs.GetByIdAsync(organizationId)
            ?? throw new InvalidOperationException("Organización no encontrada.");
        if (!org.IsActive) throw new InvalidOperationException("La organización está desactivada.");

        var subscription = await _subscriptions.GetByOrganizationAsync(organizationId)
            ?? throw new InvalidOperationException("La organización no tiene una suscripción.");
        return (org, subscription);
    }

    private async Task<bool> TrialEndingNotifiedAsync(Subscription subscription, DateTime now)
    {
        if (subscription is not { Status: SubscriptionStatus.Trial, TrialEndsAt: DateTime trialEndsAt }) return false;
        if (!SubscriptionSchedule.TrialEndingSoon(trialEndsAt, now)) return false;

        return await _subscriptions.HasEventSinceAsync(subscription.Id, SubscriptionEventKind.TrialEndingNotified,
            trialEndsAt.AddDays(-SubscriptionSchedule.TrialNoticeDays));
    }
}
