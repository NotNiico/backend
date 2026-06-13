namespace Infrastructure.Repositories;

using Application.Interfaces;
using Dapper;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class SpaceRepository : ISpaceRepository
{
    private readonly string _connectionString;

    public SpaceRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    private const string SelectColumns = @"
        SELECT Id, OrganizationId, Name, Description, Capacity, Type,
               HasProjector, HasSound, IsCoworking, RequiresApproval, IsActive, CreatedAt
        FROM Spaces";

    public async Task<Space?> GetByIdAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<Space>(
            $"{SelectColumns} WHERE Id = @Id AND OrganizationId = @OrgId",
            new { Id = id, OrgId = organizationId });
    }

    public async Task<IEnumerable<Space>> GetAllAsync(int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<Space>(
            $"{SelectColumns} WHERE OrganizationId = @OrgId AND IsActive = 1 ORDER BY Name",
            new { OrgId = organizationId });
    }

    public async Task<IEnumerable<Space>> GetAllCoworkingPublicAsync()
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<Space>(@"
            SELECT s.Id, s.OrganizationId, s.Name, s.Description, s.Capacity, s.Type,
                   s.HasProjector, s.HasSound, s.IsCoworking, s.RequiresApproval, s.IsActive, s.CreatedAt,
                   o.Name AS OrganizationName
            FROM Spaces s
            INNER JOIN Organizations o ON s.OrganizationId = o.Id
            WHERE s.IsCoworking = 1 AND s.IsActive = 1
              AND o.IsActive = 1 AND o.CoworkingPublicEnabled = 1
            ORDER BY o.Name, s.Name");
    }

    public async Task<Space?> GetPublicCoworkingByIdAsync(int id)
    {
        using var conn = CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<Space>(@"
            SELECT s.Id, s.OrganizationId, s.Name, s.Description, s.Capacity, s.Type,
                   s.HasProjector, s.HasSound, s.IsCoworking, s.RequiresApproval, s.IsActive, s.CreatedAt,
                   o.Name AS OrganizationName
            FROM Spaces s
            INNER JOIN Organizations o ON s.OrganizationId = o.Id
            WHERE s.Id = @Id AND s.IsCoworking = 1 AND s.IsActive = 1
              AND o.IsActive = 1 AND o.CoworkingPublicEnabled = 1",
            new { Id = id });
    }

    public async Task<int> CreateAsync(Space space)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Spaces (OrganizationId, Name, Description, Capacity, Type,
                                HasProjector, HasSound, IsCoworking, RequiresApproval, IsActive)
            OUTPUT INSERTED.Id
            VALUES (@OrganizationId, @Name, @Description, @Capacity, @Type,
                    @HasProjector, @HasSound, @IsCoworking, @RequiresApproval, 1)", space);
    }

    public async Task<bool> UpdateAsync(Space space)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Spaces
            SET Name = @Name, Description = @Description, Capacity = @Capacity, Type = @Type,
                HasProjector = @HasProjector, HasSound = @HasSound, IsCoworking = @IsCoworking,
                RequiresApproval = @RequiresApproval, IsActive = @IsActive
            WHERE Id = @Id AND OrganizationId = @OrganizationId", space);

        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE Spaces SET IsActive = 0 WHERE Id = @Id AND OrganizationId = @OrgId",
            new { Id = id, OrgId = organizationId });

        return rows > 0;
    }
}
