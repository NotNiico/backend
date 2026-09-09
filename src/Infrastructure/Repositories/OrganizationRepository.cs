namespace Infrastructure.Repositories;

using Application.DTOs.Organizations;
using Application.Interfaces;
using Dapper;
using Application.Time;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class OrganizationRepository : IOrganizationRepository
{
    private readonly string _connectionString;

    public OrganizationRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    public async Task<Organization?> GetByIdAsync(int id)
    {
        using var conn = CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<Organization>(@"
            SELECT Id, Name, Type, CreatedAt, IsActive, CoworkingPublicEnabled, CheckinEnabled,
                   TimeZoneId, 0 AS UserCount
            FROM Organizations
            WHERE Id = @Id",
            new { Id = id });
    }

    public async Task<IEnumerable<Organization>> GetAllAsync()
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<Organization>(@"
            SELECT o.Id, o.Name, o.Type, o.CreatedAt, o.IsActive, o.CoworkingPublicEnabled, o.CheckinEnabled,
                   o.TimeZoneId,
                   (SELECT COUNT(*) FROM Users u WHERE u.OrganizationId = o.Id AND u.IsActive = 1) AS UserCount
            FROM Organizations o
            ORDER BY o.CreatedAt DESC");
    }

    public async Task<int> CreateAsync(CreateOrganizationDto dto)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Organizations (Name, Type, IsActive, CoworkingPublicEnabled, CheckinEnabled, TimeZoneId)
            OUTPUT INSERTED.Id
            VALUES (@Name, @Type, 1, 0, 0, @TimeZoneId)",
            new { dto.Name, dto.Type, TimeZoneId = dto.TimeZoneId ?? AppTimeZone.DefaultId });
    }

    public async Task<bool> UpdateAsync(int id, UpdateOrganizationDto dto)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Organizations
            SET Name = @Name, Type = @Type, CoworkingPublicEnabled = @CoworkingPublicEnabled,
                CheckinEnabled = @CheckinEnabled, TimeZoneId = @TimeZoneId
            WHERE Id = @Id",
            new { dto.Name, dto.Type, dto.CoworkingPublicEnabled, dto.CheckinEnabled, dto.TimeZoneId, Id = id });
        return rows > 0;
    }

    public async Task<bool> DeactivateAsync(int id)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE Organizations SET IsActive = 0 WHERE Id = @Id",
            new { Id = id });
        return rows > 0;
    }
}
