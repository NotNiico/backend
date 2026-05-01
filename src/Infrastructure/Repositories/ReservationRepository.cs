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

    private const string SelectWithEverything = @"
        SELECT
            r.Id, r.OrganizationId, r.UserId, r.SpaceId, r.StartTime, r.EndTime, r.Purpose, r.Status, r.CreatedAt,
            u.Id, u.OrganizationId, u.Email, u.FullName,
            s.Id, s.OrganizationId, s.Name,
            rr.Id, rr.ReservationId, rr.ResourceId, rr.Quantity,
            res.Id, res.OrganizationId, res.Name, res.Category
        FROM Reservations r
        INNER JOIN Users u ON r.UserId = u.Id
        LEFT JOIN Spaces s ON r.SpaceId = s.Id
        LEFT JOIN ReservationResources rr ON rr.ReservationId = r.Id
        LEFT JOIN Resources res ON rr.ResourceId = res.Id";

    private async Task<List<Reservation>> QueryAggregatedAsync(SqlConnection conn, string sql, object parameters)
    {
        var seen = new Dictionary<int, Reservation>();
        var ordered = new List<Reservation>();

        await conn.QueryAsync<Reservation, User, Space, ReservationResource, Resource, Reservation>(
            sql,
            (r, u, s, rr, res) =>
            {
                if (!seen.TryGetValue(r.Id, out var reservation))
                {
                    reservation = r;
                    reservation.User = u;
                    reservation.Space = s;
                    reservation.ReservationResources = new List<ReservationResource>();
                    seen[r.Id] = reservation;
                    ordered.Add(reservation);
                }

                if (rr != null)
                {
                    rr.Resource = res!;
                    reservation.ReservationResources.Add(rr);
                }

                return reservation;
            },
            parameters,
            splitOn: "Id,Id,Id,Id");

        return ordered;
    }

    public async Task<Reservation?> GetByIdAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        var list = await QueryAggregatedAsync(
            conn,
            $"{SelectWithEverything} WHERE r.Id = @Id AND r.OrganizationId = @OrgId",
            new { Id = id, OrgId = organizationId });

        return list.FirstOrDefault();
    }

    public async Task<IEnumerable<Reservation>> GetAllByOrganizationAsync(int organizationId)
    {
        using var conn = CreateConnection();
        return await QueryAggregatedAsync(
            conn,
            $"{SelectWithEverything} WHERE r.OrganizationId = @OrgId ORDER BY r.StartTime DESC, r.Id",
            new { OrgId = organizationId });
    }

    public async Task<IEnumerable<Reservation>> GetAllByUserAsync(int userId, int organizationId)
    {
        using var conn = CreateConnection();
        return await QueryAggregatedAsync(
            conn,
            $"{SelectWithEverything} WHERE r.UserId = @UserId AND r.OrganizationId = @OrgId ORDER BY r.StartTime DESC, r.Id",
            new { UserId = userId, OrgId = organizationId });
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
                INSERT INTO Reservations (OrganizationId, UserId, SpaceId, StartTime, EndTime, Purpose, Status)
                OUTPUT INSERTED.Id
                VALUES (@OrganizationId, @UserId, @SpaceId, @StartTime, @EndTime, @Purpose, @Status)",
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

    public async Task<bool> UpdateStatusAsync(int id, string status, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE Reservations SET Status = @Status WHERE Id = @Id AND OrganizationId = @OrgId",
            new { Id = id, Status = status, OrgId = organizationId });

        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE Reservations SET Status = 'Cancelled' WHERE Id = @Id AND OrganizationId = @OrgId",
            new { Id = id, OrgId = organizationId });

        return rows > 0;
    }
}
