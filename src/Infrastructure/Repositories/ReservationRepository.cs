namespace Infrastructure.Repositories;

using Application.DTOs;
using Application.Interfaces;
using Application.Sorting;
using Dapper;
using Domain.Entities;
using Domain.Enums;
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

    private const string SelectWithUserAndTarget = $@"
        SELECT
            r.Id, r.OrganizationId, r.UserId, r.Type, r.TargetId, r.Quantity,
            r.StartTime, r.EndTime, r.Purpose, r.Status, r.HoldUntil, r.CreatedAt,
            CASE WHEN r.Type = 'Space' THEN s.Name ELSE res.Name END AS TargetName,
            CAST(CASE WHEN EXISTS (SELECT 1 FROM Checkins c WHERE c.ReservationId = r.Id)
                 THEN 1 ELSE 0 END AS bit) AS HasCheckin,
            (SELECT TOP 1 c.CheckedInAt FROM Checkins c WHERE c.ReservationId = r.Id) AS CheckedInAt,
            u.Id, u.OrganizationId, u.Email, u.FullName,
            a.Id, a.Status, a.Comments, a.DecidedAt,
            ap.Id, ap.FullName,
            {PaymentSql.Columns}
        FROM Reservations r
        INNER JOIN Users u ON r.UserId = u.Id
        LEFT JOIN Spaces s ON r.Type = 'Space' AND r.TargetId = s.Id
        LEFT JOIN Resources res ON r.Type = 'Resource' AND r.TargetId = res.Id
        LEFT JOIN Approvals a ON a.ReservationId = r.Id
        LEFT JOIN Users ap ON a.ApproverId = ap.Id
        LEFT JOIN Payments p ON p.ReservationId = r.Id";

    private const string SplitOn = "Id,Id,Id,Id";

    private static Reservation Map(Reservation r, User u, Approval? approval, User? approver, Payment? payment)
    {
        r.User = u;
        r.Payment = payment;
        if (approval != null)
        {
            approval.Approver = approver;
            r.Approval = approval;
        }
        return r;
    }

    public async Task<Reservation?> GetByIdAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync<Reservation, User, Approval, User, Payment, Reservation>(
            $"{SelectWithUserAndTarget} WHERE r.Id = @Id AND r.OrganizationId = @OrgId",
            Map,
            new { Id = id, OrgId = organizationId },
            splitOn: SplitOn);

        return rows.FirstOrDefault();
    }

    public async Task<IEnumerable<Reservation>> GetAllByOrganizationAsync(int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<Reservation, User, Approval, User, Payment, Reservation>(
            $"{SelectWithUserAndTarget} WHERE r.OrganizationId = @OrgId ORDER BY r.StartTime DESC, r.Id",
            Map,
            new { OrgId = organizationId },
            splitOn: SplitOn);
    }

    public async Task<IEnumerable<Reservation>> GetAllByUserAsync(int userId, int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<Reservation, User, Approval, User, Payment, Reservation>(
            $"{SelectWithUserAndTarget} WHERE r.UserId = @UserId AND r.OrganizationId = @OrgId ORDER BY r.StartTime DESC, r.Id",
            Map,
            new { UserId = userId, OrgId = organizationId },
            splitOn: SplitOn);
    }

    public async Task<IEnumerable<Reservation>> GetAllByUserIdAsync(int userId)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<Reservation, User, Approval, User, Payment, Reservation>(
            $"{SelectWithUserAndTarget} WHERE r.UserId = @UserId ORDER BY r.StartTime DESC, r.Id",
            Map,
            new { UserId = userId },
            splitOn: SplitOn);
    }

    public async Task<Reservation?> GetByIdForUserAsync(int id, int userId)
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync<Reservation, User, Approval, User, Payment, Reservation>(
            $"{SelectWithUserAndTarget} WHERE r.Id = @Id AND r.UserId = @UserId",
            Map,
            new { Id = id, UserId = userId },
            splitOn: SplitOn);

        return rows.FirstOrDefault();
    }

    public async Task<PagedResult<Reservation>> GetFilteredAsync(
        int organizationId, int? userId, string[]? statuses, DateTime? from, DateTime? to, ReservationType? type,
        string? search, ReservationListType? listType, ReservationOrigin? origin, DateTime utcNow, int page, int pageSize, ReservationSort? sort = null)
    {
        const string live = "r.Status IN ('Pending', 'Confirmed') AND r.EndTime > @Now";

        var where = $"WHERE r.OrganizationId = @OrgId AND {PaymentSql.PaidOrInternal}{PaymentSql.ForOrigin(origin)}";

        if (userId.HasValue)        where += " AND r.UserId = @UserId";
        if (statuses is { Length: > 0 }) where += " AND r.Status IN @Statuses";
        if (from.HasValue)          where += " AND r.EndTime > @From";
        if (to.HasValue)            where += " AND r.StartTime < @To";
        if (type.HasValue)          where += " AND r.Type = @Type";
        if (listType == ReservationListType.Upcoming) where += $" AND {live}";
        if (listType == ReservationListType.History)  where += $" AND NOT ({live})";
        if (!string.IsNullOrWhiteSpace(search))
            where += $@" AND (u.FullName {SqlLike.Insensitive} @Search
                OR u.Email {SqlLike.Insensitive} @Search
                OR CASE WHEN r.Type = 'Space' THEN s.Name ELSE res.Name END {SqlLike.Insensitive} @Search)";

        var orderBy = sort is not null
            ? ReservationSortSql.OrderBy(sort)
            : listType == ReservationListType.Upcoming
                ? "ORDER BY r.StartTime ASC, r.Id"
                : "ORDER BY r.StartTime DESC, r.Id";

        var p = new
        {
            OrgId = organizationId,
            UserId = userId,
            Statuses = statuses,
            From = from,
            To = to,
            Type = type.HasValue ? type.Value.ToString() : null,
            Now = utcNow,
            Search = string.IsNullOrWhiteSpace(search) ? null : SqlLike.Contains(search),
            Offset = (page - 1) * pageSize,
            PageSize = pageSize
        };

        var countSql = $@"SELECT COUNT(*)
            FROM Reservations r
            INNER JOIN Users u ON r.UserId = u.Id
            LEFT JOIN Spaces s ON r.Type = 'Space' AND r.TargetId = s.Id
            LEFT JOIN Resources res ON r.Type = 'Resource' AND r.TargetId = res.Id
            LEFT JOIN Payments p ON p.ReservationId = r.Id {where}";
        var dataSql  = $"{SelectWithUserAndTarget} {where} {orderBy} " +
                       "OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

        using var conn = CreateConnection();
        var total = await conn.ExecuteScalarAsync<int>(countSql, p);
        var items = (await conn.QueryAsync<Reservation, User, Approval, User, Payment, Reservation>(dataSql, Map, p, splitOn: SplitOn)).ToList();

        return new PagedResult<Reservation>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<bool> HasSpaceOverlapAsync(int spaceId, DateTime start, DateTime end, int? excludeReservationId = null)
    {
        using var conn = CreateConnection();
        var count = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(1)
            FROM Reservations
            WHERE Type = 'Space'
              AND TargetId = @SpaceId
              AND Status IN ('Pending', 'Confirmed', 'PendingPayment')
              AND StartTime < @EndTime
              AND EndTime > @StartTime
              AND (@ExcludeId IS NULL OR Id <> @ExcludeId)",
            new { SpaceId = spaceId, StartTime = start, EndTime = end, ExcludeId = excludeReservationId });

        return count > 0;
    }

    public async Task<int> GetPeakReservedQuantityAsync(int resourceId, DateTime start, DateTime end, int? excludeReservationId = null)
    {
        using var conn = CreateConnection();
        var peak = await conn.ExecuteScalarAsync<int?>(@"
            WITH Overlapping AS (
                SELECT StartTime, EndTime, Quantity
                FROM Reservations
                WHERE Type = 'Resource'
                  AND TargetId = @ResourceId
                  AND Status IN ('Pending', 'Confirmed')
                  AND StartTime < @EndTime
                  AND EndTime > @StartTime
                  AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
            ),
            Instants AS (
                SELECT @StartTime AS T
                UNION
                SELECT StartTime FROM Overlapping WHERE StartTime > @StartTime
            )
            SELECT MAX(Load)
            FROM (
                SELECT i.T, SUM(o.Quantity) AS Load
                FROM Instants i
                INNER JOIN Overlapping o ON o.StartTime <= i.T AND o.EndTime > i.T
                GROUP BY i.T
            ) AS Loads",
            new { ResourceId = resourceId, StartTime = start, EndTime = end, ExcludeId = excludeReservationId });

        return peak ?? 0;
    }

    public async Task<IEnumerable<Reservation>> GetActiveByTargetInRangeAsync(
        ReservationType type, int targetId, DateTime from, DateTime to, int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<Reservation>(@"
            SELECT Id, OrganizationId, UserId, Type, TargetId, Quantity,
                   StartTime, EndTime, Purpose, Status, CreatedAt
            FROM Reservations
            WHERE Type = @Type
              AND TargetId = @TargetId
              AND OrganizationId = @OrgId
              AND Status IN ('Pending', 'Confirmed', 'PendingPayment')
              AND StartTime < @To
              AND EndTime > @From
            ORDER BY StartTime",
            new { Type = type.ToString(), TargetId = targetId, OrgId = organizationId, From = from, To = to });
    }

    public async Task<int> CreateAsync(Reservation reservation)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Reservations
                (OrganizationId, UserId, Type, TargetId, Quantity, StartTime, EndTime, Purpose, Status, HoldUntil)
            OUTPUT INSERTED.Id
            VALUES
                (@OrganizationId, @UserId, @Type, @TargetId, @Quantity, @StartTime, @EndTime, @Purpose, @Status, @HoldUntil)",
            new
            {
                reservation.OrganizationId,
                reservation.UserId,
                Type = reservation.Type.ToString(),
                reservation.TargetId,
                reservation.Quantity,
                reservation.StartTime,
                reservation.EndTime,
                reservation.Purpose,
                reservation.Status,
                reservation.HoldUntil
            });
    }

    public async Task<bool> UpdateStatusAsync(int id, string status, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE Reservations SET Status = @Status WHERE Id = @Id AND OrganizationId = @OrgId",
            new { Id = id, Status = status, OrgId = organizationId });

        return rows > 0;
    }

    public async Task<IReadOnlyList<int>> GetPaidRequestIdsToExpireAsync(DateTime utcNow)
    {
        using var conn = CreateConnection();
        var ids = await conn.QueryAsync<int>(@"
            SELECT r.Id
            FROM Reservations r
            INNER JOIN Payments p ON p.ReservationId = r.Id
            WHERE r.Status = 'Pending'
              AND r.StartTime <= @Now
              AND p.Status = 'Approved'",
            new { Now = utcNow });

        return ids.ToList();
    }

    public async Task<int> ExpirePendingAsync(DateTime utcNow)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;

            UPDATE a
            SET a.Status = 'Cancelled'
            FROM Approvals a
            INNER JOIN Reservations r ON a.ReservationId = r.Id
            WHERE a.Status = 'Pending'
              AND r.Status = 'Cancelled';

            UPDATE a
            SET a.Status = 'Expired'
            FROM Approvals a
            INNER JOIN Reservations r ON a.ReservationId = r.Id
            WHERE a.Status = 'Pending'
              AND r.Status = 'Pending'
              AND r.StartTime <= @Now;

            UPDATE r
            SET r.Status = 'Expired'
            FROM Reservations r
            WHERE (r.Status = 'Pending' AND r.StartTime <= @Now)
               OR (r.Status = 'PendingPayment'
                   AND r.HoldUntil <= @Now
                   AND NOT EXISTS (
                       SELECT 1 FROM Payments p
                       WHERE p.ReservationId = r.Id AND p.Status = 'Approved'));

            DECLARE @expired INT = @@ROWCOUNT;

            COMMIT;

            SELECT @expired;",
            new { Now = utcNow });
    }

    public async Task<bool> DeleteAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteScalarAsync<int>(@"
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;

            UPDATE Approvals SET Status = 'Cancelled'
            WHERE ReservationId = @Id AND OrganizationId = @OrgId AND Status = 'Pending';

            UPDATE Reservations SET Status = 'Cancelled'
            WHERE Id = @Id AND OrganizationId = @OrgId;

            DECLARE @cancelled INT = @@ROWCOUNT;

            COMMIT;

            SELECT @cancelled;",
            new { Id = id, OrgId = organizationId });

        return rows > 0;
    }
}
