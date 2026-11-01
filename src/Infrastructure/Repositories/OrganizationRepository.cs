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
                   TimeZoneId, Address, Neighborhood, City, Latitude, Longitude, CommissionPercent, 0 AS UserCount
            FROM Organizations
            WHERE Id = @Id",
            new { Id = id });
    }

    public async Task<IEnumerable<Organization>> GetAllAsync()
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<Organization>(@"
            SELECT o.Id, o.Name, o.Type, o.CreatedAt, o.IsActive, o.CoworkingPublicEnabled, o.CheckinEnabled,
                   o.TimeZoneId, o.Address, o.Neighborhood, o.City, o.Latitude, o.Longitude, o.CommissionPercent,
                   (SELECT COUNT(*) FROM Users u WHERE u.OrganizationId = o.Id AND u.IsActive = 1) AS UserCount
            FROM Organizations o
            ORDER BY o.CreatedAt DESC");
    }

    public async Task<int> CreateAsync(CreateOrganizationDto dto, Subscription subscription, SubscriptionEvent created)
    {
        using var conn = CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();

        var id = await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Organizations (Name, Type, IsActive, CoworkingPublicEnabled, CheckinEnabled, TimeZoneId,
                                       Address, Neighborhood, City, Latitude, Longitude, CommissionPercent)
            OUTPUT INSERTED.Id
            VALUES (@Name, @Type, 1, @CoworkingPublicEnabled, @CheckinEnabled, @TimeZoneId,
                    @Address, @Neighborhood, @City, @Latitude, @Longitude, @CommissionPercent)",
            new
            {
                dto.Name, dto.Type, dto.CoworkingPublicEnabled, dto.CheckinEnabled,
                TimeZoneId = dto.TimeZoneId ?? AppTimeZone.DefaultId,
                dto.Address, dto.Neighborhood, dto.City, dto.Latitude, dto.Longitude, dto.CommissionPercent
            },
            tx);

        subscription.OrganizationId = id;
        await SubscriptionRepository.InsertAsync(conn, tx, subscription, created);

        await tx.CommitAsync();
        return id;
    }

    public async Task<bool> UpdateAsync(int id, UpdateOrganizationDto dto)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Organizations
            SET Name = @Name, Type = @Type, CoworkingPublicEnabled = @CoworkingPublicEnabled,
                CheckinEnabled = @CheckinEnabled, TimeZoneId = @TimeZoneId,
                Address = @Address, Neighborhood = @Neighborhood, City = @City,
                Latitude = @Latitude, Longitude = @Longitude, CommissionPercent = @CommissionPercent
            WHERE Id = @Id",
            new
            {
                dto.Name, dto.Type, dto.CoworkingPublicEnabled, dto.CheckinEnabled, dto.TimeZoneId,
                dto.Address, dto.Neighborhood, dto.City, dto.Latitude, dto.Longitude, dto.CommissionPercent, Id = id
            });
        return rows > 0;
    }

    public async Task<bool> UpdateLocationAsync(int id, OrganizationLocationDto dto)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Organizations
            SET Address = @Address, Neighborhood = @Neighborhood, City = @City,
                Latitude = @Latitude, Longitude = @Longitude
            WHERE Id = @Id",
            new { dto.Address, dto.Neighborhood, dto.City, dto.Latitude, dto.Longitude, Id = id });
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
