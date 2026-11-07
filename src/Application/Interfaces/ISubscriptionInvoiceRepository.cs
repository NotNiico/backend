namespace Application.Interfaces;

using Domain.Entities;

public interface ISubscriptionInvoiceRepository
{
    Task<int> CreateAsync(SubscriptionInvoice invoice);
    Task<SubscriptionInvoice?> GetByIdAsync(int id);
    Task<SubscriptionInvoice?> GetPendingAsync(int subscriptionId);
    Task<bool> MarkPaidAsync(SubscriptionInvoice invoice);
    Task RecordFailedAttemptAsync(SubscriptionInvoice invoice);
    Task VoidAsync(int invoiceId);
    Task<IEnumerable<SubscriptionInvoice>> GetByOrganizationAsync(int organizationId);
    Task<IEnumerable<SubscriptionInvoice>> GetAllAsync(DateTime fromUtc, DateTime toUtc);
}
