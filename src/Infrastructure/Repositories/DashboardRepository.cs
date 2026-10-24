namespace Infrastructure.Repositories;

using Application.DTOs;
using Application.Interfaces;
using Dapper;
using Application.Time;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class DashboardRepository : IDashboardRepository
{
    private readonly string _connectionString;
    private readonly TimeProvider _clock;

    public DashboardRepository(IConfiguration configuration, TimeProvider clock)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        _clock = clock;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    public async Task<DashboardDto> GetSummaryAsync(int organizationId, DateOnly? date = null)
    {
        using var conn = CreateConnection();

        var timeZoneId = await conn.ExecuteScalarAsync<string?>(
            "SELECT TimeZoneId FROM Organizations WHERE Id = @OrgId",
            new { OrgId = organizationId });
        var timeZone = AppTimeZone.Resolve(timeZoneId);

        var localDay = date?.ToDateTime(TimeOnly.MinValue)
            ?? TimeZoneInfo.ConvertTime(_clock.GetUtcNow(), timeZone).Date;
        var dayStart = AppTimeZone.ToUtc(localDay, timeZone);
        var dayEnd = AppTimeZone.ToUtc(localDay.AddDays(1), timeZone);

        const string sql = $@"
            SELECT
                COUNT(*) AS Total,
                SUM(CASE WHEN r.Status = 'Confirmed' THEN 1 ELSE 0 END) AS Confirmed,
                SUM(CASE WHEN r.Status = 'Pending'   THEN 1 ELSE 0 END) AS Pending,
                SUM(CASE WHEN r.Status = 'Cancelled' THEN 1 ELSE 0 END) AS Cancelled,
                SUM(CASE WHEN r.Status = 'Rejected'  THEN 1 ELSE 0 END) AS Rejected
            FROM Reservations r
            LEFT JOIN Payments p ON p.ReservationId = r.Id
            WHERE r.OrganizationId = @OrgId
              AND r.StartTime >= @DayStart
              AND r.StartTime <  @DayEnd
              AND {PaymentSql.PaidOrInternal};

            SELECT COUNT(*)
            FROM Approvals
            WHERE OrganizationId = @OrgId AND Status = 'Pending';";

        using var multi = await conn.QueryMultipleAsync(
            sql,
            new { OrgId = organizationId, DayStart = dayStart, DayEnd = dayEnd });

        var today = await multi.ReadSingleAsync<TodaySummaryDto>();
        var pendingApprovals = await multi.ReadSingleAsync<int>();

        return new DashboardDto
        {
            Today = today,
            PendingApprovals = pendingApprovals,
            Date = DateOnly.FromDateTime(localDay)
        };
    }

    public async Task<CalendarDto> GetCalendarAsync(int organizationId, DateOnly from, DateOnly to, string? type)
    {
        using var conn = CreateConnection();

        var timeZoneId = await conn.ExecuteScalarAsync<string?>(
            "SELECT TimeZoneId FROM Organizations WHERE Id = @OrgId",
            new { OrgId = organizationId });
        var timeZone = AppTimeZone.Resolve(timeZoneId);

        var rangeStart = AppTimeZone.ToUtc(from.ToDateTime(TimeOnly.MinValue), timeZone);
        var rangeEnd = AppTimeZone.ToUtc(to.AddDays(1).ToDateTime(TimeOnly.MinValue), timeZone);

        const string sql = @"
            SELECT
                r.Id, r.Type, r.TargetId, r.StartTime, r.EndTime, r.Status, r.Quantity, r.Purpose,
                CASE WHEN r.Type = 'Space' THEN s.Name ELSE res.Name END AS TargetName,
                CASE WHEN r.Type = 'Resource' THEN res.BookingMode END AS BookingMode,
                u.FullName AS UserFullName,
                a.Id AS ApprovalId,
                CAST(CASE WHEN EXISTS (SELECT 1 FROM Payments p WHERE p.ReservationId = r.Id)
                     THEN 1 ELSE 0 END AS bit) AS IsCoworking
            FROM Reservations r
            INNER JOIN Users u ON r.UserId = u.Id
            LEFT JOIN Spaces s ON r.Type = 'Space' AND r.TargetId = s.Id
            LEFT JOIN Resources res ON r.Type = 'Resource' AND r.TargetId = res.Id
            LEFT JOIN Approvals a ON a.ReservationId = r.Id AND a.Status = 'Pending'
            WHERE r.OrganizationId = @OrgId
              AND r.Status IN ('Pending', 'Confirmed')
              AND r.StartTime < @RangeEnd
              AND r.EndTime   > @RangeStart
              AND (@Type IS NULL OR r.Type = @Type)
            ORDER BY r.StartTime ASC, r.Id;";

        var reservations = await conn.QueryAsync<CalendarReservationDto>(
            sql,
            new { OrgId = organizationId, RangeStart = rangeStart, RangeEnd = rangeEnd, Type = type });

        return new CalendarDto
        {
            TimeZoneId = AppTimeZone.IsValidId(timeZoneId) ? timeZoneId! : AppTimeZone.DefaultId,
            From = from,
            To = to,
            Reservations = reservations.ToList()
        };
    }
}
