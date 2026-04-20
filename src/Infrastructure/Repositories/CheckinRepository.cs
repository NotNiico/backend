namespace Infrastructure.Repositories;

using Application.Interfaces;
using Dapper;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class CheckinRepository : ICheckinRepository
{
    private readonly string _connectionString;

    public CheckinRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    private const string SelectWithOrgScope = @"
        SELECT c.Id, c.ReservationId, c.QrToken, c.CheckedInAt, c.CreatedAt
        FROM Checkins c
        INNER JOIN Reservations r ON c.ReservationId = r.Id
        INNER JOIN Users u ON r.UserId = u.Id";

    public async Task<Checkin?> GetByIdAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<Checkin>(
            $"{SelectWithOrgScope} WHERE c.Id = @Id AND u.OrganizationId = @OrgId",
            new { Id = id, OrgId = organizationId });
    }

    public async Task<Checkin?> GetByReservationIdAsync(int reservationId, int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<Checkin>(
            $"{SelectWithOrgScope} WHERE c.ReservationId = @ReservationId AND u.OrganizationId = @OrgId",
            new { ReservationId = reservationId, OrgId = organizationId });
    }

    public async Task<Checkin?> GetByQrTokenAsync(string qrToken, int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<Checkin>(
            $"{SelectWithOrgScope} WHERE c.QrToken = @QrToken AND u.OrganizationId = @OrgId",
            new { QrToken = qrToken, OrgId = organizationId });
    }

    public async Task<int> CreateAsync(Checkin checkin)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Checkins (ReservationId, QrToken, CheckedInAt)
            OUTPUT INSERTED.Id
            VALUES (@ReservationId, @QrToken, @CheckedInAt)", checkin);
    }

    public async Task<bool> MarkCheckedInAsync(int id)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE Checkins SET CheckedInAt = SYSUTCDATETIME() WHERE Id = @Id AND CheckedInAt IS NULL",
            new { Id = id });

        return rows > 0;
    }
}
