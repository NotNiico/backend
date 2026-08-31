namespace Infrastructure.Repositories;

using Application.Interfaces;
using Dapper;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class SpaceImageRepository : ISpaceImageRepository
{
    private readonly string _connectionString;

    public SpaceImageRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    public async Task<IEnumerable<SpaceImage>> GetBySpaceAsync(int spaceId, int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<SpaceImage>(@"
            SELECT Id, OrganizationId, SpaceId, Url, SortOrder, CreatedAt
            FROM SpaceImages
            WHERE SpaceId = @SpaceId AND OrganizationId = @OrgId
            ORDER BY SortOrder, Id",
            new { SpaceId = spaceId, OrgId = organizationId });
    }

    public async Task<SpaceImage?> GetByIdAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<SpaceImage>(@"
            SELECT Id, OrganizationId, SpaceId, Url, SortOrder, CreatedAt
            FROM SpaceImages
            WHERE Id = @Id AND OrganizationId = @OrgId",
            new { Id = id, OrgId = organizationId });
    }

    public async Task<int> CountBySpaceAsync(int spaceId, int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM SpaceImages WHERE SpaceId = @SpaceId AND OrganizationId = @OrgId",
            new { SpaceId = spaceId, OrgId = organizationId });
    }

    public async Task<SpaceImage> CreateAsync(SpaceImage image)
    {
        using var conn = CreateConnection();
        return await conn.QuerySingleAsync<SpaceImage>(@"
            INSERT INTO SpaceImages (OrganizationId, SpaceId, Url, SortOrder)
            OUTPUT INSERTED.Id, INSERTED.OrganizationId, INSERTED.SpaceId,
                   INSERTED.Url, INSERTED.SortOrder, INSERTED.CreatedAt
            VALUES (@OrganizationId, @SpaceId, @Url,
                    ISNULL((SELECT MAX(SortOrder) + 1 FROM SpaceImages
                            WHERE SpaceId = @SpaceId AND OrganizationId = @OrganizationId), 0))",
            image);
    }

    public async Task<bool> DeleteAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "DELETE FROM SpaceImages WHERE Id = @Id AND OrganizationId = @OrgId",
            new { Id = id, OrgId = organizationId });

        return rows > 0;
    }
}
