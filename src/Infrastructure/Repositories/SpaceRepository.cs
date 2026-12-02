namespace Infrastructure.Repositories;

using Application.Interfaces;
using Application.Scheduling;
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
               HasProjector, HasSound, IsCoworking, RequiresApproval, IsActive,
               MinDurationMinutes, MaxDurationMinutes, CreatedAt
        FROM Spaces";

    private const string SelectCoworkingPublic = @"
        SELECT s.Id, s.OrganizationId, s.Name, s.Description, s.Capacity, s.Type,
               s.HasProjector, s.HasSound, s.IsCoworking, s.RequiresApproval, s.IsActive,
               s.MinDurationMinutes, s.MaxDurationMinutes, s.CreatedAt,
               o.Name AS OrganizationName,
               cr.Id, cr.OrganizationId, cr.SpaceId, cr.HourlyPrice, cr.DailyPrice, cr.Currency, cr.UpdatedAt,
               o.Id, o.Address, o.Neighborhood, o.City, o.Latitude, o.Longitude
        FROM Spaces s
        INNER JOIN Organizations o ON s.OrganizationId = o.Id
        INNER JOIN CoworkingRates cr ON cr.SpaceId = s.Id
        WHERE s.IsCoworking = 1 AND s.IsActive = 1
          AND " + SubscriptionSql.CoworkingPublished;

    private const string SelectImagesColumns = @"
        SELECT si.Id, si.OrganizationId, si.SpaceId, si.Url, si.SortOrder, si.CreatedAt
        FROM SpaceImages si";

    private const string SelectBusinessHoursColumns = @"
        SELECT bh.Id, bh.SpaceId AS OwnerId, bh.DayOfWeek, bh.IsOpen, bh.OpenTime, bh.CloseTime
        FROM SpaceBusinessHours bh";

    private static void AttachImages(IEnumerable<Space> spaces, IEnumerable<SpaceImage> images)
    {
        var bySpace = images
            .GroupBy(i => i.SpaceId)
            .ToDictionary(g => g.Key, g => (ICollection<SpaceImage>)g.ToList());

        foreach (var space in spaces)
            if (bySpace.TryGetValue(space.Id, out var list))
                space.Images = list;
    }

    private static void AttachBusinessHours(IEnumerable<Space> spaces, IEnumerable<BusinessHours> hours)
    {
        var bySpace = hours
            .GroupBy(h => h.OwnerId)
            .ToDictionary(g => g.Key, g => (ICollection<BusinessHours>)g.ToList());

        foreach (var space in spaces)
            if (bySpace.TryGetValue(space.Id, out var list))
                space.BusinessHours = list;
    }

    private static Space AttachRateAndOrganization(Space space, CoworkingRate rate, Organization organization)
    {
        space.Rate = rate;
        space.Organization = organization;
        return space;
    }

    public async Task<Space?> GetByIdAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        using var multi = await conn.QueryMultipleAsync($@"
            {SelectColumns} WHERE Id = @Id AND OrganizationId = @OrgId AND ArchivedAt IS NULL;

            {SelectImagesColumns}
            WHERE si.SpaceId = @Id AND si.OrganizationId = @OrgId
            ORDER BY si.SortOrder, si.Id;

            {SelectBusinessHoursColumns}
            WHERE bh.SpaceId = @Id
            ORDER BY bh.DayOfWeek;",
            new { Id = id, OrgId = organizationId });

        var space = await multi.ReadSingleOrDefaultAsync<Space>();
        var images = await multi.ReadAsync<SpaceImage>();
        var hours = await multi.ReadAsync<BusinessHours>();

        if (space == null) return null;

        AttachImages(new[] { space }, images);
        AttachBusinessHours(new[] { space }, hours);
        return space;
    }

    public async Task<IEnumerable<Space>> GetAllAsync(int organizationId, bool includeInactive = false)
    {
        using var conn = CreateConnection();
        using var multi = await conn.QueryMultipleAsync($@"
            {SelectColumns} WHERE OrganizationId = @OrgId AND ArchivedAt IS NULL AND (@IncludeInactive = 1 OR IsActive = 1) ORDER BY Name;

            {SelectImagesColumns}
            INNER JOIN Spaces s ON si.SpaceId = s.Id
            WHERE si.OrganizationId = @OrgId AND s.ArchivedAt IS NULL AND (@IncludeInactive = 1 OR s.IsActive = 1)
            ORDER BY si.SpaceId, si.SortOrder, si.Id;

            {SelectBusinessHoursColumns}
            INNER JOIN Spaces s ON bh.SpaceId = s.Id
            WHERE s.OrganizationId = @OrgId AND s.ArchivedAt IS NULL AND (@IncludeInactive = 1 OR s.IsActive = 1)
            ORDER BY bh.SpaceId, bh.DayOfWeek;",
            new { OrgId = organizationId, IncludeInactive = includeInactive });

        var spaces = (await multi.ReadAsync<Space>()).ToList();
        var images = await multi.ReadAsync<SpaceImage>();
        var hours = await multi.ReadAsync<BusinessHours>();

        AttachImages(spaces, images);
        AttachBusinessHours(spaces, hours);
        return spaces;
    }

    public async Task<IEnumerable<Space>> GetAllCoworkingPublicAsync()
    {
        using var conn = CreateConnection();
        using var multi = await conn.QueryMultipleAsync($@"
            {SelectCoworkingPublic} ORDER BY o.Name, s.Name;

            {SelectImagesColumns}
            INNER JOIN Spaces s ON si.SpaceId = s.Id
            INNER JOIN Organizations o ON s.OrganizationId = o.Id
            WHERE s.IsCoworking = 1 AND s.IsActive = 1
              AND {SubscriptionSql.CoworkingPublished}
            ORDER BY si.SpaceId, si.SortOrder, si.Id;

            {SelectBusinessHoursColumns}
            INNER JOIN Spaces s ON bh.SpaceId = s.Id
            INNER JOIN Organizations o ON s.OrganizationId = o.Id
            WHERE s.IsCoworking = 1 AND s.IsActive = 1
              AND {SubscriptionSql.CoworkingPublished}
            ORDER BY bh.SpaceId, bh.DayOfWeek;");

        var spaces = multi.Read<Space, CoworkingRate, Organization, Space>(AttachRateAndOrganization, splitOn: "Id,Id").ToList();
        var images = await multi.ReadAsync<SpaceImage>();
        var hours = await multi.ReadAsync<BusinessHours>();

        AttachImages(spaces, images);
        AttachBusinessHours(spaces, hours);
        return spaces;
    }

    public async Task<Space?> GetPublicCoworkingByIdAsync(int id)
    {
        using var conn = CreateConnection();
        using var multi = await conn.QueryMultipleAsync($@"
            {SelectCoworkingPublic} AND s.Id = @Id;

            {SelectImagesColumns}
            INNER JOIN Spaces s ON si.SpaceId = s.Id
            INNER JOIN Organizations o ON s.OrganizationId = o.Id
            WHERE s.Id = @Id AND s.IsCoworking = 1 AND s.IsActive = 1
              AND {SubscriptionSql.CoworkingPublished}
            ORDER BY si.SortOrder, si.Id;

            {SelectBusinessHoursColumns}
            WHERE bh.SpaceId = @Id
            ORDER BY bh.DayOfWeek;",
            new { Id = id });

        var space = multi.Read<Space, CoworkingRate, Organization, Space>(AttachRateAndOrganization, splitOn: "Id,Id").FirstOrDefault();
        var images = await multi.ReadAsync<SpaceImage>();
        var hours = await multi.ReadAsync<BusinessHours>();

        if (space == null) return null;

        AttachImages(new[] { space }, images);
        AttachBusinessHours(new[] { space }, hours);
        return space;
    }

    public async Task<int> CreateAsync(Space space)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Spaces (OrganizationId, Name, Description, Capacity, Type,
                                HasProjector, HasSound, IsCoworking, RequiresApproval, IsActive,
                                MinDurationMinutes, MaxDurationMinutes)
            OUTPUT INSERTED.Id
            VALUES (@OrganizationId, @Name, @Description, @Capacity, @Type,
                    @HasProjector, @HasSound, @IsCoworking, @RequiresApproval, 1,
                    @MinDurationMinutes, @MaxDurationMinutes)", space);
    }

    public async Task<bool> UpdateAsync(Space space)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Spaces
            SET Name = @Name, Description = @Description, Capacity = @Capacity, Type = @Type,
                HasProjector = @HasProjector, HasSound = @HasSound, IsCoworking = @IsCoworking,
                RequiresApproval = @RequiresApproval, IsActive = @IsActive,
                MinDurationMinutes = @MinDurationMinutes, MaxDurationMinutes = @MaxDurationMinutes
            WHERE Id = @Id AND OrganizationId = @OrganizationId", space);

        return rows > 0;
    }

    public async Task ReplaceBusinessHoursAsync(int spaceId, IEnumerable<BusinessHours> hours)
    {
        var rows = hours.Select(h => new
        {
            SpaceId = spaceId,
            DayOfWeek = (byte)h.DayOfWeek,
            h.IsOpen,
            h.OpenTime,
            h.CloseTime,
        }).ToList();

        using var conn = CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();

        await conn.ExecuteAsync(
            "DELETE FROM SpaceBusinessHours WHERE SpaceId = @SpaceId",
            new { SpaceId = spaceId }, tx);

        await conn.ExecuteAsync(@"
            INSERT INTO SpaceBusinessHours (SpaceId, DayOfWeek, IsOpen, OpenTime, CloseTime)
            VALUES (@SpaceId, @DayOfWeek, @IsOpen, @OpenTime, @CloseTime)",
            rows, tx);

        tx.Commit();
    }

    public async Task<bool> DeleteAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE Spaces SET IsActive = 0 WHERE Id = @Id AND OrganizationId = @OrgId",
            new { Id = id, OrgId = organizationId });

        return rows > 0;
    }

    public async Task<TargetHistory> GetHistoryAsync(int id, int organizationId, DateTime now)
    {
        using var conn = CreateConnection();
        return await conn.QuerySingleAsync<TargetHistory>($@"
            SELECT COUNT(*) AS Reservations,
                   COALESCE(SUM(CASE WHEN Status IN ({TargetRemoval.ActiveStatuses}) AND EndTime > @Now THEN 1 ELSE 0 END), 0) AS Upcoming
            FROM Reservations
            WHERE Type = 'Space' AND TargetId = @Id AND OrganizationId = @OrgId",
            new { Id = id, OrgId = organizationId, Now = now });
    }

    public async Task ArchiveAsync(int id, int organizationId, DateTime archivedAt)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE Spaces SET ArchivedAt = @ArchivedAt, IsActive = 0 WHERE Id = @Id AND OrganizationId = @OrgId",
            new { Id = id, OrgId = organizationId, ArchivedAt = archivedAt });
    }

    public async Task<IReadOnlyList<string>> RemoveAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();
        var args = new { Id = id, OrgId = organizationId };

        var images = (await conn.QueryAsync<string>(
            "SELECT Url FROM SpaceImages WHERE SpaceId = @Id AND OrganizationId = @OrgId", args, tx)).ToList();

        await conn.ExecuteAsync(@"
            DELETE FROM CoworkingRates WHERE SpaceId = @Id AND OrganizationId = @OrgId;
            DELETE FROM SpaceImages WHERE SpaceId = @Id AND OrganizationId = @OrgId;
            DELETE FROM SpaceBusinessHours WHERE SpaceId = @Id;
            DELETE FROM Spaces WHERE Id = @Id AND OrganizationId = @OrgId;", args, tx);

        tx.Commit();
        return images;
    }
}
