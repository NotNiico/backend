namespace Application.Interfaces;

using Application.Payments;
using Domain.Entities;

public interface ISubscriptionBillingService
{
    Task PayAsync(int organizationId, int? planId, CardInput? card);
    Task ChangePlanAsync(int organizationId, int planId, CardInput? card, int byUserId);
    Task UpdateCardAsync(int organizationId, CardInput card);
    Task SetCancellationAsync(int organizationId, bool cancel, int byUserId);
    Task MarkPaidAsync(int invoiceId, int byUserId);
    Task<IEnumerable<SubscriptionInvoice>> GetInvoicesAsync(int organizationId);
    Task<IEnumerable<SubscriptionInvoice>> GetAllInvoicesAsync(DateTime fromUtc, DateTime toUtc);
    Task RunLifecycleAsync();
}
