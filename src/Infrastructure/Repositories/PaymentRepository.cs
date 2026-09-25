namespace Infrastructure.Repositories;

using Application.Interfaces;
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
        SELECT Id, OrganizationId, ReservationId, Amount, Currency, Status,
               MpPreferenceId, MpPaymentId, MpStatusDetail, CreatedAt, UpdatedAt, RefundedAt
        FROM Payments";

    public async Task<int> CreateAsync(Payment payment)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Payments (OrganizationId, ReservationId, Amount, Currency, Status, MpPreferenceId)
            OUTPUT INSERTED.Id
            VALUES (@OrganizationId, @ReservationId, @Amount, @Currency, @Status, @MpPreferenceId)",
            new
            {
                payment.OrganizationId,
                payment.ReservationId,
                payment.Amount,
                payment.Currency,
                Status = payment.Status.ToString(),
                payment.MpPreferenceId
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

    public async Task<bool> MarkApprovedAsync(int reservationId, string? mpPaymentId, string? mpStatusDetail)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Payments
            SET Status = 'Approved',
                MpPaymentId = COALESCE(@MpPaymentId, MpPaymentId),
                MpStatusDetail = @MpStatusDetail,
                UpdatedAt = SYSUTCDATETIME()
            WHERE ReservationId = @ReservationId AND Status = 'Pending'",
            new { ReservationId = reservationId, MpPaymentId = mpPaymentId, MpStatusDetail = mpStatusDetail });

        return rows > 0;
    }
}
