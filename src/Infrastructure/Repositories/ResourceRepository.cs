namespace Infrastructure.Repositories;

using Application.Interfaces;
using Dapper;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class ResourceRepository : IResourceRepository
{
    private readonly string _connectionString;

    public ResourceRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    private const string SelectColumns = @"
        SELECT Id, OrganizationId, Name, Category, Description, Quantity, ImageUrl,
               RequiresApproval, IsActive, CreatedAt
        FROM Resources";

    public async Task<Resource?> GetByIdAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<Resource>(
            $"{SelectColumns} WHERE Id = @Id AND OrganizationId = @OrgId",
            new { Id = id, OrgId = organizationId });
    }

    public async Task<IEnumerable<Resource>> GetAllAsync(int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<Resource>(
            $"{SelectColumns} WHERE OrganizationId = @OrgId AND IsActive = 1 ORDER BY Name",
            new { OrgId = organizationId });
    }

    public async Task<int> CreateAsync(Resource resource)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Resources (OrganizationId, Name, Category, Description, Quantity,
                                   RequiresApproval, IsActive)
            OUTPUT INSERTED.Id
            VALUES (@OrganizationId, @Name, @Category, @Description, @Quantity,
                    @RequiresApproval, 1)", resource);
    }

    public async Task<bool> UpdateAsync(Resource resource)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Resources
            SET Name = @Name, Category = @Category, Description = @Description,
                Quantity = @Quantity, RequiresApproval = @RequiresApproval, IsActive = @IsActive
            WHERE Id = @Id AND OrganizationId = @OrganizationId", resource);

        return rows > 0;
    }

    public async Task<bool> UpdateImageAsync(int id, int organizationId, string? imageUrl)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE Resources SET ImageUrl = @ImageUrl WHERE Id = @Id AND OrganizationId = @OrgId",
            new { Id = id, OrgId = organizationId, ImageUrl = imageUrl });

        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE Resources SET IsActive = 0 WHERE Id = @Id AND OrganizationId = @OrgId",
            new { Id = id, OrgId = organizationId });

        return rows > 0;
    }
}
