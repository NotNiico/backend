namespace Infrastructure.Repositories;

using Application.Interfaces;
using Application.Payments;
using Dapper;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class PayoutRepository : IPayoutRepository
{
    private readonly string _connectionString;

    public PayoutRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    private const string SelectColumns = @"
        SELECT Id, OrganizationId, PayoutAccountId, Kind, PeriodStart, PeriodEnd, Amount, Currency,
               TransferId, CreatedAt, CreatedByUserId
        FROM Payouts";

    public async Task<int> CreateWithEntryAsync(Payout payout, string description)
    {
        using var conn = CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();

        payout.Id = await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Payouts
                (OrganizationId, PayoutAccountId, Kind, PeriodStart, PeriodEnd, Amount, Currency,
                 TransferId, CreatedAt, CreatedByUserId)
            OUTPUT INSERTED.Id
            VALUES
                (@OrganizationId, @PayoutAccountId, @Kind, @PeriodStart, @PeriodEnd, @Amount, @Currency,
                 @TransferId, @CreatedAt, @CreatedByUserId)",
            new
            {
                payout.OrganizationId,
                payout.PayoutAccountId,
                Kind = payout.Kind.ToString(),
                payout.PeriodStart,
                payout.PeriodEnd,
                payout.Amount,
                payout.Currency,
                payout.TransferId,
                payout.CreatedAt,
                payout.CreatedByUserId
            },
            tx);

        var entry = LedgerPostings.ForPayout(payout, description);

        await conn.ExecuteAsync(@"
            INSERT INTO LedgerEntries
                (OrganizationId, PayoutId, Account, Kind, Amount, Currency, Description, OccurredAt)
            VALUES
                (@OrganizationId, @PayoutId, @Account, @Kind, @Amount, @Currency, @Description, @OccurredAt)",
            new
            {
                entry.OrganizationId,
                entry.PayoutId,
                Account = entry.Account.ToString(),
                Kind = entry.Kind.ToString(),
                entry.Amount,
                entry.Currency,
                entry.Description,
                entry.OccurredAt
            },
            tx);

        await tx.CommitAsync();
        return payout.Id;
    }

    public async Task<Payout?> GetLastAsync(int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<Payout>(
            $"{SelectColumns} WHERE OrganizationId = @OrgId ORDER BY PeriodEnd DESC, Id DESC",
            new { OrgId = organizationId });
    }

    public async Task<bool> HasMonthlyAsync(int organizationId, DateTime periodEnd)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<bool>(@"
            SELECT CAST(CASE WHEN EXISTS (
                SELECT 1 FROM Payouts
                WHERE OrganizationId = @OrgId AND Kind = 'Monthly' AND PeriodEnd = @PeriodEnd
            ) THEN 1 ELSE 0 END AS bit)",
            new { OrgId = organizationId, PeriodEnd = periodEnd });
    }

    public async Task<bool> HasNoticeAsync(int organizationId, DateTime periodEnd, string kind)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<bool>(@"
            SELECT CAST(CASE WHEN EXISTS (
                SELECT 1 FROM PayoutNotices
                WHERE OrganizationId = @OrgId AND PeriodEnd = @PeriodEnd AND Kind = @Kind
            ) THEN 1 ELSE 0 END AS bit)",
            new { OrgId = organizationId, PeriodEnd = periodEnd, Kind = kind });
    }

    public async Task<bool> TryRecordNoticeAsync(int organizationId, DateTime periodEnd, string kind)
    {
        using var conn = CreateConnection();
        try
        {
            var rows = await conn.ExecuteAsync(@"
                INSERT INTO PayoutNotices (OrganizationId, PeriodEnd, Kind)
                SELECT @OrgId, @PeriodEnd, @Kind
                WHERE NOT EXISTS (
                    SELECT 1 FROM PayoutNotices
                    WHERE OrganizationId = @OrgId AND PeriodEnd = @PeriodEnd AND Kind = @Kind)",
                new { OrgId = organizationId, PeriodEnd = periodEnd, Kind = kind });

            return rows > 0;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return false;
        }
    }
}
