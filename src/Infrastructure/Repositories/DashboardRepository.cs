namespace Infrastructure.Repositories;

using Application.DTOs;
using Application.Interfaces;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class DashboardRepository : IDashboardRepository
{
    private readonly string _connectionString;
    private readonly TimeZoneInfo _timeZone;
    private const string DefaultTimeZoneId = "America/Argentina/Buenos_Aires";

    public DashboardRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;

        var timeZoneId = configuration["App:TimeZone"] ?? DefaultTimeZoneId;
        try
        {
            _timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            _timeZone = TimeZoneInfo.Local;
        }
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    public async Task<DashboardDto> GetSummaryAsync(int organizationId, DateOnly? date = null)
    {
        var localNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, _timeZone).DateTime;
        var dayStart = date?.ToDateTime(TimeOnly.MinValue) ?? localNow.Date;
        var dayEnd = dayStart.AddDays(1);

        const string sql = @"
            SELECT
                COUNT(*) AS Total,
                SUM(CASE WHEN Status = 'Confirmed' THEN 1 ELSE 0 END) AS Confirmed,
                SUM(CASE WHEN Status = 'Pending'   THEN 1 ELSE 0 END) AS Pending,
                SUM(CASE WHEN Status = 'Cancelled' THEN 1 ELSE 0 END) AS Cancelled,
                SUM(CASE WHEN Status = 'Rejected'  THEN 1 ELSE 0 END) AS Rejected
            FROM Reservations
            WHERE OrganizationId = @OrgId
              AND StartTime >= @DayStart
              AND StartTime <  @DayEnd;

            SELECT COUNT(*)
            FROM Approvals
            WHERE OrganizationId = @OrgId AND Status = 'Pending';

            SELECT COUNT(*)
            FROM Users
            WHERE OrganizationId = @OrgId AND IsActive = 1;

            SELECT
                r.Id, r.Type, r.StartTime, r.EndTime, r.Status,
                CASE WHEN r.Type = 'Space' THEN s.Name ELSE res.Name END AS TargetName,
                u.FullName AS UserFullName,
                a.Id AS ApprovalId
            FROM Reservations r
            INNER JOIN Users u ON r.UserId = u.Id
            LEFT JOIN Spaces s ON r.Type = 'Space' AND r.TargetId = s.Id
            LEFT JOIN Resources res ON r.Type = 'Resource' AND r.TargetId = res.Id
            LEFT JOIN Approvals a ON a.ReservationId = r.Id AND a.Status = 'Pending'
            WHERE r.OrganizationId = @OrgId
              AND r.Status IN ('Pending', 'Confirmed')
              AND r.StartTime < @DayEnd
              AND r.EndTime   > @DayStart
            ORDER BY r.StartTime ASC;

            SELECT Id, Name
            FROM Spaces
            WHERE OrganizationId = @OrgId AND IsActive = 1
            ORDER BY Name;

            SELECT MIN(StartTime)
            FROM Reservations
            WHERE OrganizationId = @OrgId
              AND Status IN ('Pending', 'Confirmed')
              AND StartTime >= @DayEnd;

            SELECT MAX(StartTime)
            FROM Reservations
            WHERE OrganizationId = @OrgId
              AND Status IN ('Pending', 'Confirmed')
              AND StartTime < @DayStart;";

        using var conn = CreateConnection();
        using var multi = await conn.QueryMultipleAsync(
            sql,
            new { OrgId = organizationId, DayStart = dayStart, DayEnd = dayEnd });

        var today = await multi.ReadSingleAsync<TodaySummaryDto>();
        var pendingApprovals = await multi.ReadSingleAsync<int>();
        var activeUsers = await multi.ReadSingleAsync<int>();
        var todayReservations = (await multi.ReadAsync<DayReservationDto>()).ToList();
        var spaces = (await multi.ReadAsync<SpaceRowDto>()).ToList();
        var nextReservationStart = await multi.ReadSingleOrDefaultAsync<DateTime?>();
        var previousReservationStart = await multi.ReadSingleOrDefaultAsync<DateTime?>();

        return new DashboardDto
        {
            Today = today,
            PendingApprovals = pendingApprovals,
            ActiveUsers = activeUsers,
            TodayReservations = todayReservations,
            Spaces = spaces,
            NextReservationStart = nextReservationStart,
            PreviousReservationStart = previousReservationStart,
            Date = DateOnly.FromDateTime(dayStart)
        };
    }
}
