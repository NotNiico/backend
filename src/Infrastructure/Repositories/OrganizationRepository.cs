namespace Infrastructure.Repositories;

using Application.DTOs.Organizations;
using Application.Interfaces;
using Application.Organizations;
using Dapper;
using Application.Time;
using Domain.Entities;
using Domain.Enums;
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
            SELECT Id, Name, Type, CreatedAt, IsActive, ArchivedAt, CoworkingPublicEnabled, CheckinEnabled,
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
            WHERE o.ArchivedAt IS NULL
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

    public async Task<bool> UpdateServicesAsync(int id, OrganizationServicesDto dto)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Organizations
            SET CoworkingPublicEnabled = @CoworkingPublicEnabled, CheckinEnabled = @CheckinEnabled
            WHERE Id = @Id",
            new { dto.CoworkingPublicEnabled, dto.CheckinEnabled, Id = id });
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

    public async Task<bool> ActivateAsync(int id)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE Organizations SET IsActive = 1 WHERE Id = @Id",
            new { Id = id });
        return rows > 0;
    }

    private const string MoneyHistory = @"
        SELECT (SELECT COUNT(*) FROM LedgerEntries WHERE OrganizationId = @Id) AS LedgerEntries,
               (SELECT COUNT(*) FROM SubscriptionInvoices WHERE OrganizationId = @Id AND Status = @Paid) AS PaidInvoices";

    public async Task<OrganizationMoneyHistory> GetMoneyHistoryAsync(int id)
    {
        using var conn = CreateConnection();
        return await conn.QuerySingleAsync<OrganizationMoneyHistory>(
            MoneyHistory, new { Id = id, Paid = InvoiceStatus.Paid.ToString() });
    }

    public async Task<IReadOnlyList<string>?> DeleteAsync(int id)
    {
        using var conn = CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();
        var args = new { Id = id, Paid = InvoiceStatus.Paid.ToString(), SuperAdmin = (int)RoleType.SuperAdmin };

        var history = await conn.QuerySingleAsync<OrganizationMoneyHistory>(MoneyHistory, args, tx);
        if (!OrganizationRemoval.CanDelete(history))
            return null;

        var images = (await conn.QueryAsync<string>(@"
            SELECT Url FROM SpaceImages WHERE OrganizationId = @Id
            UNION ALL
            SELECT ImageUrl FROM Resources WHERE OrganizationId = @Id AND ImageUrl IS NOT NULL", args, tx)).ToList();

        await conn.ExecuteAsync(@"
            DELETE FROM Payments WHERE OrganizationId = @Id;
            DELETE FROM Approvals WHERE OrganizationId = @Id;
            DELETE FROM Checkins WHERE OrganizationId = @Id;
            DELETE FROM Reservations WHERE OrganizationId = @Id;

            DELETE FROM SubscriptionInvoices WHERE OrganizationId = @Id;
            DELETE FROM SubscriptionEvents WHERE SubscriptionId IN (SELECT Id FROM Subscriptions WHERE OrganizationId = @Id);
            DELETE FROM Subscriptions WHERE OrganizationId = @Id;

            DELETE FROM CoworkingRates WHERE OrganizationId = @Id;
            DELETE FROM SpaceImages WHERE OrganizationId = @Id;
            DELETE FROM SpaceBusinessHours WHERE SpaceId IN (SELECT Id FROM Spaces WHERE OrganizationId = @Id);
            DELETE FROM Spaces WHERE OrganizationId = @Id;
            DELETE FROM ResourceBusinessHours WHERE ResourceId IN (SELECT Id FROM Resources WHERE OrganizationId = @Id);
            DELETE FROM Resources WHERE OrganizationId = @Id;

            DELETE FROM PayoutNotices WHERE OrganizationId = @Id;
            DELETE FROM Payouts WHERE OrganizationId = @Id;
            DELETE FROM PayoutAccounts WHERE OrganizationId = @Id;

            UPDATE Users SET OrganizationId = NULL WHERE OrganizationId = @Id AND RoleId = @SuperAdmin;
            DELETE FROM UserTokens WHERE UserId IN (SELECT Id FROM Users WHERE OrganizationId = @Id);
            DELETE FROM RefreshTokens WHERE UserId IN (SELECT Id FROM Users WHERE OrganizationId = @Id);
            DELETE FROM Users WHERE OrganizationId = @Id;

            DELETE FROM Organizations WHERE Id = @Id;", args, tx);

        tx.Commit();
        return images;
    }

    public async Task ArchiveAsync(int id, DateTime archivedAt)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(@"
            UPDATE Organizations SET ArchivedAt = @ArchivedAt, IsActive = 0 WHERE Id = @Id;
            UPDATE RefreshTokens SET IsRevoked = 1
            WHERE UserId IN (SELECT Id FROM Users WHERE OrganizationId = @Id AND RoleId <> @SuperAdmin);
            UPDATE Users SET IsActive = 0 WHERE OrganizationId = @Id AND RoleId <> @SuperAdmin;",
            new { Id = id, ArchivedAt = archivedAt, SuperAdmin = (int)RoleType.SuperAdmin });
    }
}
