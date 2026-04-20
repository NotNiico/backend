namespace Infrastructure.Repositories;

using Application.Interfaces;
using Dapper;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class ReservationRepository : IReservationRepository
{
    private readonly string _connectionString;

    public ReservationRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    private const string SelectWithDetails = @"
        SELECT r.Id, r.UserId, r.SpaceId, r.StartTime, r.EndTime, r.Purpose, r.Status, r.CreatedAt,
               u.Id, u.OrganizationId, u.Email, u.FullName,
               s.Id, s.OrganizationId, s.Name
        FROM Reservations r
        INNER JOIN Users u ON r.UserId = u.Id
        LEFT JOIN Spaces s ON r.SpaceId = s.Id";

    private static Reservation Map(Reservation r, User u, Space? s)
    {
        r.User = u;
        r.Space = s;
        return r;
    }

    public async Task<Reservation?> GetByIdAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync<Reservation, User, Space, Reservation>(
            $"{SelectWithDetails} WHERE r.Id = @Id AND u.OrganizationId = @OrgId",
            Map,
            new { Id = id, OrgId = organizationId },
            splitOn: "Id,Id");

        return rows.FirstOrDefault();
    }

    public async Task<IEnumerable<Reservation>> GetAllByOrganizationAsync(int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<Reservation, User, Space, Reservation>(
            $"{SelectWithDetails} WHERE u.OrganizationId = @OrgId ORDER BY r.StartTime DESC",
            Map,
            new { OrgId = organizationId },
            splitOn: "Id,Id");
    }

    public async Task<IEnumerable<Reservation>> GetAllByUserAsync(int userId)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<Reservation, User, Space, Reservation>(
            $"{SelectWithDetails} WHERE r.UserId = @UserId ORDER BY r.StartTime DESC",
            Map,
            new { UserId = userId },
            splitOn: "Id,Id");
    }

    public async Task<IEnumerable<ReservationResource>> GetResourcesAsync(int reservationId)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<ReservationResource, Resource, ReservationResource>(@"
            SELECT rr.Id, rr.ReservationId, rr.ResourceId, rr.Quantity,
                   res.Id, res.Name, res.Category
            FROM ReservationResources rr
            INNER JOIN Resources res ON rr.ResourceId = res.Id
            WHERE rr.ReservationId = @ReservationId",
            (rr, res) => { rr.Resource = res; return rr; },
            new { ReservationId = reservationId },
            splitOn: "Id");
    }

    public async Task<bool> HasOverlapAsync(int spaceId, DateTime start, DateTime end, int? excludeReservationId = null)
    {
        using var conn = CreateConnection();
        var count = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(1)
            FROM Reservations
            WHERE SpaceId = @SpaceId
              AND Status IN ('Pending', 'Confirmed')
              AND StartTime < @EndTime
              AND EndTime > @StartTime
              AND (@ExcludeId IS NULL OR Id <> @ExcludeId)",
            new { SpaceId = spaceId, StartTime = start, EndTime = end, ExcludeId = excludeReservationId });

        return count > 0;
    }

    public async Task<int> CreateAsync(Reservation reservation, IEnumerable<ReservationResource> resources)
    {
        using var conn = CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();

        try
        {
            var reservationId = await conn.ExecuteScalarAsync<int>(@"
                INSERT INTO Reservations (UserId, SpaceId, StartTime, EndTime, Purpose, Status)
                OUTPUT INSERTED.Id
                VALUES (@UserId, @SpaceId, @StartTime, @EndTime, @Purpose, @Status)",
                reservation, tx);

            foreach (var r in resources)
            {
                r.ReservationId = reservationId;
                await conn.ExecuteAsync(@"
                    INSERT INTO ReservationResources (ReservationId, ResourceId, Quantity)
                    VALUES (@ReservationId, @ResourceId, @Quantity)",
                    r, tx);
            }

            tx.Commit();
            return reservationId;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task<bool> UpdateStatusAsync(int id, string status)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE Reservations SET Status = @Status WHERE Id = @Id",
            new { Id = id, Status = status });

        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE r
            SET r.Status = 'Cancelled'
            FROM Reservations r
            INNER JOIN Users u ON r.UserId = u.Id
            WHERE r.Id = @Id AND u.OrganizationId = @OrgId",
            new { Id = id, OrgId = organizationId });

        return rows > 0;
    }
}
