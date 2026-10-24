namespace Application.Interfaces;

using Domain.Entities;

public interface IPayoutAccountRepository
{
    Task<PayoutAccount?> GetActiveAsync(int organizationId);
    Task<PayoutAccount?> GetByIdAsync(int id);
    Task<int> ReplaceActiveAsync(PayoutAccount account, DateTime replacedAt);
}
