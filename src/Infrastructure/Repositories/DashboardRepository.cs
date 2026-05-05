namespace Infrastructure.Repositories;

using Application.DTOs;
using Application.Interfaces;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class DashboardRepository : IDashboardRepository
{
    private readonly string _connectionString;

    public DashboardRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    public async Task<DashboardDto> GetSummaryAsync(int organizationId)
    {
        const string sql = @"
            SELECT
                COUNT(*) AS Total,
                SUM(CASE WHEN Status = 'Confirmed' THEN 1 ELSE 0 END) AS Confirmed,
                SUM(CASE WHEN Status = 'Pending'   THEN 1 ELSE 0 END) AS Pending,
                SUM(CASE WHEN Status = 'Cancelled' THEN 1 ELSE 0 END) AS Cancelled
            FROM Reservations
            WHERE OrganizationId = @OrgId
              AND CAST(StartTime AS DATE) = CAST(SYSUTCDATETIME() AS DATE);

            SELECT COUNT(*)
            FROM Approvals
            WHERE OrganizationId = @OrgId AND Status = 'Pending';

            SELECT COUNT(*)
            FROM Users
            WHERE OrganizationId = @OrgId AND IsActive = 1;

            SELECT TOP 10
                r.Id, r.Type, r.StartTime, r.EndTime, r.Status,
                CASE WHEN r.Type = 'Space' THEN s.Name ELSE res.Name END AS TargetName,
                u.FullName AS UserFullName
            FROM Reservations r
            INNER JOIN Users u ON r.UserId = u.Id
            LEFT JOIN Spaces s ON r.Type = 'Space' AND r.TargetId = s.Id
            LEFT JOIN Resources res ON r.Type = 'Resource' AND r.TargetId = res.Id
            WHERE r.OrganizationId = @OrgId
              AND r.Status IN ('Pending', 'Confirmed')
              AND r.StartTime > SYSUTCDATETIME()
            ORDER BY r.StartTime ASC;";

        using var conn = CreateConnection();
        using var multi = await conn.QueryMultipleAsync(sql, new { OrgId = organizationId });

        var today = await multi.ReadSingleAsync<TodaySummaryDto>();
        var pendingApprovals = await multi.ReadSingleAsync<int>();
        var activeUsers = await multi.ReadSingleAsync<int>();
        var upcoming = (await multi.ReadAsync<UpcomingReservationDto>()).ToList();

        return new DashboardDto
        {
            Today = today,
            PendingApprovals = pendingApprovals,
            ActiveUsers = activeUsers,
            UpcomingReservations = upcoming
        };
    }
}
