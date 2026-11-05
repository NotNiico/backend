namespace Application.Interfaces;

using Application.Subscriptions;
using Domain.Entities;

public interface ISubscriptionNotifier
{
    Task TrialEndingAsync(Organization organization, Plan trialPlan, Plan nextPlan, DateTime trialEndsAt, PlanUsage usage);
    Task TrialEndedAsync(Organization organization, Plan trialPlan, Plan nextPlan, PlanUsage usage, DateTime paymentDeadline);
    Task PaymentReceivedAsync(Organization organization, SubscriptionInvoice invoice);
    Task PaymentFailedAsync(Organization organization, SubscriptionInvoice invoice, string? reason, bool willRetry);
    Task SuspendedAsync(Organization organization, string planName);
    Task PlanChangedAsync(Organization organization, Plan from, Plan to, decimal charged);
    Task PlanScheduledAsync(Organization organization, Plan from, Plan to, DateTime effectiveAt);
    Task CancellationScheduledAsync(Organization organization, DateTime endsAt);
}
