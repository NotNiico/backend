namespace Application.Interfaces;

using Application.Earnings;

public interface ILedgerRepository
{
    Task<IReadOnlyList<EarningsMovement>> GetMovementsAsync(int organizationId, DateTime from, DateTime to, int? spaceId);
    Task<IReadOnlyList<BalanceRow>> GetBalanceRowsAsync(int organizationId);
    Task<IReadOnlyList<PlatformEarningsRow>> GetPlatformSummaryAsync(DateTime from, DateTime to);
}
