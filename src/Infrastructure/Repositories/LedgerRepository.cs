namespace Infrastructure.Repositories;

using Application.Earnings;
using Application.Interfaces;
using Application.Payouts;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class LedgerRepository : ILedgerRepository
{
    private readonly string _connectionString;

    public LedgerRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    public async Task<IReadOnlyList<EarningsMovement>> GetMovementsAsync(int organizationId, DateTime from, DateTime to, int? spaceId)
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync<EarningsMovement>(@"
            SELECT l.Id AS EntryId, l.OccurredAt, l.Kind, l.ReservationId,
                   r.TargetId AS SpaceId, s.Name AS SpaceName, r.StartTime, r.EndTime,
                   u.FullName AS CustomerName, u.Email AS CustomerEmail,
                   COALESCE(p.ProviderPaymentId, po.TransferId) AS OperationId,
                   pa.AccountNumber AS PayoutAccount,
                   l.Amount + COALESCE(pl.Amount, 0) AS Gross,
                   COALESCE(pl.Amount, 0) AS Commission,
                   l.Amount AS Net
            FROM LedgerEntries l
            LEFT JOIN LedgerEntries pl
                   ON pl.PaymentId = l.PaymentId
                  AND pl.Account = 'Platform'
                  AND pl.Kind = CASE l.Kind WHEN 'Sale' THEN 'Commission'
                                            WHEN 'Refund' THEN 'CommissionReversal' END
            LEFT JOIN Payments p ON p.Id = l.PaymentId
            LEFT JOIN Payouts po ON po.Id = l.PayoutId
            LEFT JOIN PayoutAccounts pa ON pa.Id = po.PayoutAccountId
            LEFT JOIN Reservations r ON r.Id = l.ReservationId
            LEFT JOIN Spaces s ON r.Type = 'Space' AND s.Id = r.TargetId
            LEFT JOIN Users u ON u.Id = r.UserId
            WHERE l.Account = 'Organization'
              AND l.OrganizationId = @OrgId
              AND l.OccurredAt >= @From
              AND l.OccurredAt < @To
              AND (@SpaceId IS NULL OR (r.Type = 'Space' AND r.TargetId = @SpaceId))
            ORDER BY l.OccurredAt DESC, l.Id DESC",
            new { OrgId = organizationId, From = from, To = to, SpaceId = spaceId });

        var movements = rows.ToList();
        foreach (var m in movements.Where(m => m.PayoutAccount is not null))
            m.PayoutAccount = BankAccountRules.Mask(m.PayoutAccount!);

        return movements;
    }

    public async Task<IReadOnlyList<BalanceRow>> GetBalanceRowsAsync(int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync<BalanceRow>(@"
            SELECT l.Kind, l.Amount, r.Status AS ReservationStatus, r.StartTime
            FROM LedgerEntries l
            LEFT JOIN Reservations r ON r.Id = l.ReservationId
            WHERE l.Account = 'Organization' AND l.OrganizationId = @OrgId",
            new { OrgId = organizationId });

        return rows.ToList();
    }

    public async Task<IReadOnlyList<PlatformEarningsRow>> GetPlatformSummaryAsync(DateTime from, DateTime to)
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync<PlatformEarningsRow>(@"
            SELECT o.Id AS OrganizationId, o.Name AS OrganizationName,
                   o.CoworkingPublicEnabled, o.CommissionPercent,
                   CAST(CASE WHEN pa.Id IS NULL THEN 0 ELSE 1 END AS bit) AS HasPayoutAccount,
                   COALESCE(SUM(CASE WHEN l.Kind IN ('Sale', 'Commission')
                                      AND l.OccurredAt >= @From AND l.OccurredAt < @To THEN l.Amount END), 0) AS Charged,
                   COALESCE(-SUM(CASE WHEN l.Kind IN ('Refund', 'CommissionReversal')
                                       AND l.OccurredAt >= @From AND l.OccurredAt < @To THEN l.Amount END), 0) AS Refunded,
                   COALESCE(SUM(CASE WHEN l.Account = 'Platform'
                                      AND l.OccurredAt >= @From AND l.OccurredAt < @To THEN l.Amount END), 0) AS Commission,
                   COALESCE(SUM(CASE WHEN l.Account = 'Platform' THEN l.Amount END), 0) AS CommissionAllTime,
                   COALESCE(SUM(CASE WHEN l.Account = 'Organization' THEN l.Amount END), 0) AS OrganizationBalance
            FROM Organizations o
            LEFT JOIN LedgerEntries l ON l.OrganizationId = o.Id
            LEFT JOIN PayoutAccounts pa ON pa.OrganizationId = o.Id AND pa.IsActive = 1
            WHERE o.CoworkingPublicEnabled = 1 OR l.Id IS NOT NULL
            GROUP BY o.Id, o.Name, o.CoworkingPublicEnabled, o.CommissionPercent, pa.Id
            ORDER BY Commission DESC, o.Name",
            new { From = from, To = to });

        return rows.ToList();
    }
}
