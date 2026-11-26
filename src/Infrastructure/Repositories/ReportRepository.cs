namespace Infrastructure.Repositories;

using Application.Interfaces;
using Application.Reports;
using Application.Scheduling;
using Dapper;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class ReportRepository : IReportRepository
{
    private readonly string _connectionString;

    public ReportRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    public async Task<ReportData> GetOccupancyDataAsync(int organizationId, DateTime from, DateTime to)
    {
        const string sql = $@"
            SELECT
                r.Type, r.TargetId, ISNULL(r.Quantity, 1) AS Quantity, r.UserId,
                CAST(CASE WHEN p.Id IS NULL THEN 0 ELSE 1 END AS bit) AS IsExternal,
                r.StartTime, r.EndTime, r.Status,
                CAST(CASE WHEN c.Id IS NULL THEN 0 ELSE 1 END AS bit) AS HasCheckin,
                c.CheckedInAt,
                a.Status AS ApprovalStatus, a.CreatedAt AS ApprovalCreatedAt, a.DecidedAt AS ApprovalDecidedAt
            FROM Reservations r
            LEFT JOIN Payments p ON p.ReservationId = r.Id
            LEFT JOIN Checkins c ON c.ReservationId = r.Id
            LEFT JOIN Approvals a ON a.ReservationId = r.Id
            WHERE r.OrganizationId = @OrgId
              AND r.StartTime < @To
              AND r.EndTime > @From
              AND r.Status <> 'PendingPayment'
              AND {PaymentSql.PaidOrInternal};

            SELECT 'Space' AS Type, Id, Name, IsActive, CreatedAt
            FROM Spaces
            WHERE OrganizationId = @OrgId;

            SELECT 'Resource' AS Type, Id, Name, IsActive, CreatedAt, Quantity, BookingMode
            FROM Resources
            WHERE OrganizationId = @OrgId;

            SELECT bh.SpaceId AS OwnerId, bh.DayOfWeek, bh.IsOpen, bh.OpenTime, bh.CloseTime
            FROM SpaceBusinessHours bh
            INNER JOIN Spaces s ON s.Id = bh.SpaceId
            WHERE s.OrganizationId = @OrgId;

            SELECT bh.ResourceId AS OwnerId, bh.DayOfWeek, bh.IsOpen, bh.OpenTime, bh.CloseTime
            FROM ResourceBusinessHours bh
            INNER JOIN Resources res ON res.Id = bh.ResourceId
            WHERE res.OrganizationId = @OrgId;

            SELECT COUNT(*)
            FROM Users
            WHERE OrganizationId = @OrgId AND IsActive = 1;";

        using var conn = CreateConnection();
        using var multi = await conn.QueryMultipleAsync(sql, new { OrgId = organizationId, From = from, To = to });

        var reservations = (await multi.ReadAsync<ReportReservation>()).ToList();
        var spaces = (await multi.ReadAsync<ReportTarget>()).ToList();
        var resources = (await multi.ReadAsync<ReportTarget>()).ToList();
        var spaceHours = (await multi.ReadAsync<BusinessHours>()).ToLookup(h => h.OwnerId);
        var resourceHours = (await multi.ReadAsync<BusinessHours>()).ToLookup(h => h.OwnerId);
        var activeUsers = await multi.ReadSingleAsync<int>();

        AttachHours(spaces, spaceHours);
        AttachHours(resources, resourceHours);

        return new ReportData(reservations, [.. spaces, .. resources], activeUsers);
    }

    private static void AttachHours(IEnumerable<ReportTarget> targets, ILookup<int, BusinessHours> hours)
    {
        foreach (var target in targets)
            target.Hours = hours.Contains(target.Id)
                ? hours[target.Id].ToList()
                : BusinessHoursPolicy.Default(target.Id);
    }
}
