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
               RequiresApproval, IsActive, BookingMode,
               MinDurationMinutes, MaxDurationMinutes, MinDurationDays, MaxDurationDays,
               CreatedAt
        FROM Resources";

    private const string SelectBusinessHoursColumns = @"
        SELECT bh.Id, bh.ResourceId AS OwnerId, bh.DayOfWeek, bh.IsOpen, bh.OpenTime, bh.CloseTime
        FROM ResourceBusinessHours bh";

    private static object ToParams(Resource r) => new
    {
        r.Id,
        r.OrganizationId,
        r.Name,
        r.Category,
        r.Description,
        r.Quantity,
        r.RequiresApproval,
        r.IsActive,
        BookingMode = r.BookingMode.ToString(),
        r.MinDurationMinutes,
        r.MaxDurationMinutes,
        r.MinDurationDays,
        r.MaxDurationDays,
    };

    private static void AttachBusinessHours(
        IEnumerable<Resource> resources, IEnumerable<BusinessHours> hours)
    {
        var byResource = hours
            .GroupBy(h => h.OwnerId)
            .ToDictionary(g => g.Key, g => (ICollection<BusinessHours>)g.ToList());

        foreach (var resource in resources)
            if (byResource.TryGetValue(resource.Id, out var list))
                resource.BusinessHours = list;
    }

    public async Task<Resource?> GetByIdAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        using var multi = await conn.QueryMultipleAsync($@"
            {SelectColumns} WHERE Id = @Id AND OrganizationId = @OrgId;

            {SelectBusinessHoursColumns}
            WHERE bh.ResourceId = @Id
            ORDER BY bh.DayOfWeek;",
            new { Id = id, OrgId = organizationId });

        var resource = await multi.ReadSingleOrDefaultAsync<Resource>();
        var hours = await multi.ReadAsync<BusinessHours>();

        if (resource == null) return null;

        AttachBusinessHours(new[] { resource }, hours);
        return resource;
    }

    public async Task<IEnumerable<Resource>> GetAllAsync(int organizationId)
    {
        using var conn = CreateConnection();
        using var multi = await conn.QueryMultipleAsync($@"
            {SelectColumns} WHERE OrganizationId = @OrgId AND IsActive = 1 ORDER BY Name;

            {SelectBusinessHoursColumns}
            INNER JOIN Resources r ON bh.ResourceId = r.Id
            WHERE r.OrganizationId = @OrgId AND r.IsActive = 1
            ORDER BY bh.ResourceId, bh.DayOfWeek;",
            new { OrgId = organizationId });

        var resources = (await multi.ReadAsync<Resource>()).ToList();
        var hours = await multi.ReadAsync<BusinessHours>();

        AttachBusinessHours(resources, hours);
        return resources;
    }

    public async Task ReplaceBusinessHoursAsync(int resourceId, IEnumerable<BusinessHours> hours)
    {
        var rows = hours.Select(h => new
        {
            ResourceId = resourceId,
            DayOfWeek = (byte)h.DayOfWeek,
            h.IsOpen,
            h.OpenTime,
            h.CloseTime,
        }).ToList();

        using var conn = CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();

        await conn.ExecuteAsync(
            "DELETE FROM ResourceBusinessHours WHERE ResourceId = @ResourceId",
            new { ResourceId = resourceId }, tx);

        await conn.ExecuteAsync(@"
            INSERT INTO ResourceBusinessHours (ResourceId, DayOfWeek, IsOpen, OpenTime, CloseTime)
            VALUES (@ResourceId, @DayOfWeek, @IsOpen, @OpenTime, @CloseTime)",
            rows, tx);

        tx.Commit();
    }

    public async Task<int> CreateAsync(Resource resource)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Resources (OrganizationId, Name, Category, Description, Quantity,
                                   RequiresApproval, IsActive, BookingMode,
                                   MinDurationMinutes, MaxDurationMinutes,
                                   MinDurationDays, MaxDurationDays)
            OUTPUT INSERTED.Id
            VALUES (@OrganizationId, @Name, @Category, @Description, @Quantity,
                    @RequiresApproval, 1, @BookingMode,
                    @MinDurationMinutes, @MaxDurationMinutes,
                    @MinDurationDays, @MaxDurationDays)",
            ToParams(resource));
    }

    public async Task<bool> UpdateAsync(Resource resource)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Resources
            SET Name = @Name, Category = @Category, Description = @Description,
                Quantity = @Quantity, RequiresApproval = @RequiresApproval, IsActive = @IsActive,
                BookingMode = @BookingMode,
                MinDurationMinutes = @MinDurationMinutes, MaxDurationMinutes = @MaxDurationMinutes,
                MinDurationDays = @MinDurationDays, MaxDurationDays = @MaxDurationDays
            WHERE Id = @Id AND OrganizationId = @OrganizationId",
            ToParams(resource));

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
