namespace Application.Interfaces;

using Domain.Entities;

public interface IPayoutRepository
{
    Task<int> CreateWithEntryAsync(Payout payout, string description);
    Task<Payout?> GetLastAsync(int organizationId);
    Task<bool> HasMonthlyAsync(int organizationId, DateTime periodEnd);
    Task<bool> TryRecordNoticeAsync(int organizationId, DateTime periodEnd, string kind);
    Task<bool> HasNoticeAsync(int organizationId, DateTime periodEnd, string kind);
}
