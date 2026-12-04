namespace Infrastructure.Repositories;

using Application.DTOs;
using Application.Interfaces;
using Application.Scheduling;
using Dapper;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class CoworkingRateRepository : ICoworkingRateRepository
{
    private readonly string _connectionString;

    public CoworkingRateRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    public async Task<IEnumerable<SpaceRateDto>> GetSpacesWithRatesAsync(int organizationId)
    {
        using var conn = CreateConnection();
        using var multi = await conn.QueryMultipleAsync($@"
            SELECT s.Id AS SpaceId, s.Name AS SpaceName,
                   s.MinDurationMinutes, s.MaxDurationMinutes,
                   CAST(CASE WHEN {SubscriptionSql.CoworkingEnabled} THEN 1 ELSE 0 END AS bit) AS CoworkingPublicEnabled,
                   cr.HourlyPrice, cr.DailyPrice,
                   COALESCE(cr.Currency, 'ARS') AS Currency,
                   cr.UpdatedAt
            FROM Spaces s
            INNER JOIN Organizations o ON o.Id = s.OrganizationId
            LEFT JOIN CoworkingRates cr ON cr.SpaceId = s.Id
            WHERE s.OrganizationId = @OrgId AND s.IsCoworking = 1 AND s.IsActive = 1
            ORDER BY s.Name;

            SELECT bh.Id, bh.SpaceId AS OwnerId, bh.DayOfWeek, bh.IsOpen, bh.OpenTime, bh.CloseTime
            FROM SpaceBusinessHours bh
            INNER JOIN Spaces s ON s.Id = bh.SpaceId
            WHERE s.OrganizationId = @OrgId AND s.IsCoworking = 1 AND s.IsActive = 1
            ORDER BY bh.SpaceId, bh.DayOfWeek;",
            new { OrgId = organizationId });

        var spaces = (await multi.ReadAsync<SpaceRateDto>()).ToList();
        var hours = await multi.ReadAsync<BusinessHours>();

        var byOwner = hours
            .GroupBy(h => h.OwnerId)
            .ToDictionary(g => g.Key, g => g.Select(BusinessHoursPolicy.ToDto).ToList());

        foreach (var space in spaces)
            if (byOwner.TryGetValue(space.SpaceId, out var list))
                space.BusinessHours = list;

        return spaces;
    }

    public async Task<CoworkingRate?> GetBySpaceIdAsync(int spaceId, int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<CoworkingRate>(@"
            SELECT Id, OrganizationId, SpaceId, HourlyPrice, DailyPrice, Currency, UpdatedAt
            FROM CoworkingRates
            WHERE SpaceId = @SpaceId AND OrganizationId = @OrgId",
            new { SpaceId = spaceId, OrgId = organizationId });
    }

    public async Task UpsertAsync(CoworkingRate rate)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(@"
            UPDATE CoworkingRates
            SET HourlyPrice = @HourlyPrice, DailyPrice = @DailyPrice, UpdatedAt = SYSUTCDATETIME()
            WHERE SpaceId = @SpaceId AND OrganizationId = @OrganizationId;

            IF @@ROWCOUNT = 0
                INSERT INTO CoworkingRates (OrganizationId, SpaceId, HourlyPrice, DailyPrice)
                VALUES (@OrganizationId, @SpaceId, @HourlyPrice, @DailyPrice);",
            new { rate.OrganizationId, rate.SpaceId, rate.HourlyPrice, rate.DailyPrice });
    }

    public async Task<bool> DeleteBySpaceIdAsync(int spaceId, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "DELETE FROM CoworkingRates WHERE SpaceId = @SpaceId AND OrganizationId = @OrgId",
            new { SpaceId = spaceId, OrgId = organizationId });

        return rows > 0;
    }
}
