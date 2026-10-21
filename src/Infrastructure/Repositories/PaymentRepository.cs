namespace Infrastructure.Repositories;

using Application.Interfaces;
using Application.Payments;
using Dapper;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class PaymentRepository : IPaymentRepository
{
    private readonly string _connectionString;

    public PaymentRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    private const string SelectColumns = @"
        SELECT Id, OrganizationId, ReservationId, Amount, Currency, Status, Provider, ProviderPaymentId,
               StatusDetail, CardBrand, CardLast4, PaidAt, AttemptCount, CommissionPercent, CommissionAmount,
               CreatedAt, UpdatedAt, RefundedAt
        FROM Payments";

    public async Task<int> CreateAsync(Payment payment)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Payments (OrganizationId, ReservationId, Amount, Currency, Status, Provider)
            OUTPUT INSERTED.Id
            VALUES (@OrganizationId, @ReservationId, @Amount, @Currency, @Status, @Provider)",
            new
            {
                payment.OrganizationId,
                payment.ReservationId,
                payment.Amount,
                payment.Currency,
                Status = payment.Status.ToString(),
                payment.Provider
            });
    }

    public async Task<Payment?> GetByReservationIdAsync(int reservationId)
    {
        using var conn = CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<Payment>(
            $"{SelectColumns} WHERE ReservationId = @ReservationId",
            new { ReservationId = reservationId });
    }

    public async Task<IReadOnlyDictionary<int, Payment>> GetByReservationIdsAsync(IEnumerable<int> reservationIds)
    {
        var ids = reservationIds.Distinct().ToArray();
        if (ids.Length == 0) return new Dictionary<int, Payment>();

        using var conn = CreateConnection();
        var rows = await conn.QueryAsync<Payment>(
            $"{SelectColumns} WHERE ReservationId IN @Ids",
            new { Ids = ids });

        return rows.ToDictionary(p => p.ReservationId);
    }

    public async Task<bool> MarkApprovedAsync(
        int reservationId, string? providerPaymentId, string? statusDetail, CardInput? card, DateTime paidAt,
        FeeSplit fee, IReadOnlyList<LedgerEntry> entries)
    {
        using var conn = CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();

        var rows = await conn.ExecuteAsync(@"
            UPDATE Payments
            SET Status = 'Approved',
                ProviderPaymentId = COALESCE(@ProviderPaymentId, ProviderPaymentId),
                StatusDetail = @StatusDetail,
                CardBrand = COALESCE(@CardBrand, CardBrand),
                CardLast4 = COALESCE(@CardLast4, CardLast4),
                PaidAt = @PaidAt,
                CommissionPercent = @CommissionPercent,
                CommissionAmount = @CommissionAmount,
                AttemptCount = AttemptCount + 1,
                UpdatedAt = SYSUTCDATETIME()
            WHERE ReservationId = @ReservationId AND Status IN ('Pending', 'Rejected')",
            new
            {
                ReservationId = reservationId,
                ProviderPaymentId = providerPaymentId,
                StatusDetail = statusDetail,
                CardBrand = card?.Brand,
                CardLast4 = card?.Last4,
                PaidAt = paidAt,
                CommissionPercent = fee.Percent,
                CommissionAmount = fee.Commission
            },
            tx);

        return await CommitWithEntriesAsync(conn, tx, rows, entries);
    }

    public async Task<bool> MarkRejectedAsync(int reservationId, string statusDetail, CardInput card)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Payments
            SET Status = 'Rejected',
                StatusDetail = @StatusDetail,
                CardBrand = @CardBrand,
                CardLast4 = @CardLast4,
                AttemptCount = AttemptCount + 1,
                UpdatedAt = SYSUTCDATETIME()
            WHERE ReservationId = @ReservationId AND Status IN ('Pending', 'Rejected')",
            new
            {
                ReservationId = reservationId,
                StatusDetail = statusDetail,
                CardBrand = card.Brand,
                CardLast4 = card.Last4
            });

        return rows > 0;
    }

    public async Task<bool> MarkRefundedAsync(int reservationId, DateTime refundedAt, IReadOnlyList<LedgerEntry> entries)
    {
        using var conn = CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();

        var rows = await conn.ExecuteAsync(@"
            UPDATE Payments
            SET Status = 'Refunded',
                RefundedAt = @RefundedAt,
                UpdatedAt = SYSUTCDATETIME()
            WHERE ReservationId = @ReservationId AND Status = 'Approved'",
            new { ReservationId = reservationId, RefundedAt = refundedAt },
            tx);

        return await CommitWithEntriesAsync(conn, tx, rows, entries);
    }

    private static async Task<bool> CommitWithEntriesAsync(
        SqlConnection conn, SqlTransaction tx, int updatedRows, IReadOnlyList<LedgerEntry> entries)
    {
        if (updatedRows == 0)
        {
            await tx.RollbackAsync();
            return false;
        }

        await conn.ExecuteAsync(@"
            INSERT INTO LedgerEntries
                (OrganizationId, PaymentId, ReservationId, Account, Kind, Amount, Currency, Description, OccurredAt)
            VALUES
                (@OrganizationId, @PaymentId, @ReservationId, @Account, @Kind, @Amount, @Currency, @Description, @OccurredAt)",
            entries.Select(e => new
            {
                e.OrganizationId,
                e.PaymentId,
                e.ReservationId,
                Account = e.Account.ToString(),
                Kind = e.Kind.ToString(),
                e.Amount,
                e.Currency,
                e.Description,
                e.OccurredAt
            }),
            tx);

        await tx.CommitAsync();
        return true;
    }
}
