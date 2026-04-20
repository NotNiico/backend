namespace Infrastructure.Repositories;

using Application.Interfaces;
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

    private const string SelectWithSpace = @"
        SELECT cr.Id, cr.SpaceId, cr.Period, cr.Price, cr.Currency, cr.IsActive,
               s.Id, s.OrganizationId, s.Name, s.IsCoworking
        FROM CoworkingRates cr
        INNER JOIN Spaces s ON cr.SpaceId = s.Id";

    private static CoworkingRate Map(CoworkingRate cr, Space s)
    {
        cr.Space = s;
        return cr;
    }

    public async Task<CoworkingRate?> GetByIdAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync<CoworkingRate, Space, CoworkingRate>(
            $"{SelectWithSpace} WHERE cr.Id = @Id AND s.OrganizationId = @OrgId",
            Map,
            new { Id = id, OrgId = organizationId },
            splitOn: "Id");

        return rows.FirstOrDefault();
    }

    public async Task<IEnumerable<CoworkingRate>> GetAllByOrganizationAsync(int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<CoworkingRate, Space, CoworkingRate>(
            $"{SelectWithSpace} WHERE s.OrganizationId = @OrgId AND cr.IsActive = 1 ORDER BY s.Name, cr.Period",
            Map,
            new { OrgId = organizationId },
            splitOn: "Id");
    }

    public async Task<IEnumerable<CoworkingRate>> GetBySpaceIdAsync(int spaceId, int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<CoworkingRate, Space, CoworkingRate>(
            $"{SelectWithSpace} WHERE cr.SpaceId = @SpaceId AND s.OrganizationId = @OrgId ORDER BY cr.Period",
            Map,
            new { SpaceId = spaceId, OrgId = organizationId },
            splitOn: "Id");
    }

    public async Task<int> CreateAsync(CoworkingRate rate)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO CoworkingRates (SpaceId, Period, Price, Currency, IsActive)
            OUTPUT INSERTED.Id
            VALUES (@SpaceId, @Period, @Price, @Currency, 1)", rate);
    }

    public async Task<bool> UpdateAsync(CoworkingRate rate, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE cr
            SET cr.Period = @Period, cr.Price = @Price, cr.Currency = @Currency, cr.IsActive = @IsActive
            FROM CoworkingRates cr
            INNER JOIN Spaces s ON cr.SpaceId = s.Id
            WHERE cr.Id = @Id AND s.OrganizationId = @OrgId",
            new { rate.Id, rate.Period, rate.Price, rate.Currency, rate.IsActive, OrgId = organizationId });

        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE cr
            SET cr.IsActive = 0
            FROM CoworkingRates cr
            INNER JOIN Spaces s ON cr.SpaceId = s.Id
            WHERE cr.Id = @Id AND s.OrganizationId = @OrgId",
            new { Id = id, OrgId = organizationId });

        return rows > 0;
    }
}
