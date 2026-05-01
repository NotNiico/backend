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
        SELECT cr.Id, cr.OrganizationId, cr.SpaceId, cr.Period, cr.Price, cr.Currency, cr.IsActive,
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
            $"{SelectWithSpace} WHERE cr.Id = @Id AND cr.OrganizationId = @OrgId",
            Map,
            new { Id = id, OrgId = organizationId },
            splitOn: "Id");

        return rows.FirstOrDefault();
    }

    public async Task<IEnumerable<CoworkingRate>> GetAllByOrganizationAsync(int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<CoworkingRate, Space, CoworkingRate>(
            $"{SelectWithSpace} WHERE cr.OrganizationId = @OrgId AND cr.IsActive = 1 ORDER BY s.Name, cr.Period",
            Map,
            new { OrgId = organizationId },
            splitOn: "Id");
    }

    public async Task<IEnumerable<CoworkingRate>> GetBySpaceIdAsync(int spaceId, int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<CoworkingRate, Space, CoworkingRate>(
            $"{SelectWithSpace} WHERE cr.SpaceId = @SpaceId AND cr.OrganizationId = @OrgId ORDER BY cr.Period",
            Map,
            new { SpaceId = spaceId, OrgId = organizationId },
            splitOn: "Id");
    }

    public async Task<int> CreateAsync(CoworkingRate rate)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO CoworkingRates (OrganizationId, SpaceId, Period, Price, Currency, IsActive)
            OUTPUT INSERTED.Id
            VALUES (@OrganizationId, @SpaceId, @Period, @Price, @Currency, 1)", rate);
    }

    public async Task<bool> UpdateAsync(CoworkingRate rate, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE CoworkingRates
            SET Period = @Period, Price = @Price, Currency = @Currency, IsActive = @IsActive
            WHERE Id = @Id AND OrganizationId = @OrgId",
            new { rate.Id, rate.Period, rate.Price, rate.Currency, rate.IsActive, OrgId = organizationId });

        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE CoworkingRates SET IsActive = 0 WHERE Id = @Id AND OrganizationId = @OrgId",
            new { Id = id, OrgId = organizationId });

        return rows > 0;
    }
}
