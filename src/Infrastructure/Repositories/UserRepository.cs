namespace Infrastructure.Repositories;

using Application.DTOs;
using Application.Interfaces;
using Dapper;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class UserRepository : IUserRepository
{
    private readonly string _connectionString;

    public UserRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    private const string SelectUserWithRole = @"
        SELECT u.Id, u.OrganizationId, u.RoleId, u.Email, u.PasswordHash,
               u.FullName, u.CreatedAt, u.IsActive, u.MustChangePassword,
               u.InvitationToken, u.InvitationTokenExpiry,
               u.ResetToken, u.ResetTokenExpiry,
               r.Id, r.Name, r.Description
        FROM Users u
        INNER JOIN Roles r ON u.RoleId = r.Id";

    public async Task<User?> GetByIdAsync(int id)
    {
        using var conn = CreateConnection();
        var users = await conn.QueryAsync<User, Role, User>(
            $"{SelectUserWithRole} WHERE u.Id = @Id",
            (u, r) => { u.Role = r; return u; },
            new { Id = id },
            splitOn: "Id");

        return users.FirstOrDefault();
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        using var conn = CreateConnection();
        var users = await conn.QueryAsync<User, Role, User>(
            $"{SelectUserWithRole} WHERE u.Email = @Email",
            (u, r) => { u.Role = r; return u; },
            new { Email = email },
            splitOn: "Id");

        return users.FirstOrDefault();
    }

    public async Task<User?> GetByInvitationTokenAsync(string token)
    {
        using var conn = CreateConnection();
        var users = await conn.QueryAsync<User, Role, User>(
            $"{SelectUserWithRole} WHERE u.InvitationToken = @Token",
            (u, r) => { u.Role = r; return u; },
            new { Token = token },
            splitOn: "Id");

        return users.FirstOrDefault();
    }

    public async Task<User?> GetByResetTokenAsync(string token)
    {
        using var conn = CreateConnection();
        var users = await conn.QueryAsync<User, Role, User>(
            $"{SelectUserWithRole} WHERE u.ResetToken = @Token",
            (u, r) => { u.Role = r; return u; },
            new { Token = token },
            splitOn: "Id");

        return users.FirstOrDefault();
    }

    public async Task<PagedResult<User>> GetAllByOrganizationAsync(
        int organizationId, string? search, string? role, string? status, int page, int pageSize)
    {
        var where = "WHERE u.OrganizationId = @OrgId";

        if (!string.IsNullOrWhiteSpace(search))
            where += $" AND (u.FullName {SqlLike.Insensitive} @Search OR u.Email {SqlLike.Insensitive} @Search)";
        if (!string.IsNullOrWhiteSpace(role))
            where += " AND r.Name = @Role";
        where += status switch
        {
            "active" => " AND u.IsActive = 1",
            "inactive" => " AND u.IsActive = 0 AND u.InvitationToken IS NULL",
            "invited" => " AND u.IsActive = 0 AND u.InvitationToken IS NOT NULL",
            _ => string.Empty,
        };

        var p = new
        {
            OrgId = organizationId,
            Search = string.IsNullOrWhiteSpace(search) ? null : SqlLike.Contains(search),
            Role = role,
            Offset = (page - 1) * pageSize,
            PageSize = pageSize
        };

        using var conn = CreateConnection();
        var total = await conn.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM Users u INNER JOIN Roles r ON u.RoleId = r.Id {where}", p);

        var items = (await conn.QueryAsync<User, Role, User>(
            $"{SelectUserWithRole} {where} ORDER BY u.FullName " +
            "OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",
            (u, r) => { u.Role = r; return u; },
            p,
            splitOn: "Id")).ToList();

        return new PagedResult<User> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
    }

    public async Task<int> CreateAsync(User user)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Users (OrganizationId, RoleId, Email, PasswordHash, FullName, IsActive,
                               MustChangePassword, InvitationToken, InvitationTokenExpiry)
            OUTPUT INSERTED.Id
            VALUES (@OrganizationId, @RoleId, @Email, @PasswordHash, @FullName, @IsActive,
                    @MustChangePassword, @InvitationToken, @InvitationTokenExpiry)",
            user);
    }

    public async Task<bool> UpdateAsync(User user)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Users
            SET FullName = @FullName, Email = @Email, RoleId = @RoleId, IsActive = @IsActive
            WHERE Id = @Id", user);

        return rows > 0;
    }

    public async Task<bool> UpdatePasswordAsync(int id, string passwordHash)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE Users SET PasswordHash = @Hash, MustChangePassword = 0 WHERE Id = @Id",
            new { Id = id, Hash = passwordHash });

        return rows > 0;
    }

    public async Task<bool> UpdateInvitationTokenAsync(int id, string? token, DateTime? expiry)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE Users SET InvitationToken = @Token, InvitationTokenExpiry = @Expiry WHERE Id = @Id",
            new { Id = id, Token = token, Expiry = expiry });
        return rows > 0;
    }

    public async Task<bool> UpdateResetTokenAsync(int id, string? token, DateTime? expiry)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE Users SET ResetToken = @Token, ResetTokenExpiry = @Expiry WHERE Id = @Id",
            new { Id = id, Token = token, Expiry = expiry });
        return rows > 0;
    }

    public async Task<bool> ActivateAsync(int id, string passwordHash)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Users
            SET IsActive = 1, PasswordHash = @Hash, MustChangePassword = 0,
                InvitationToken = NULL, InvitationTokenExpiry = NULL
            WHERE Id = @Id",
            new { Id = id, Hash = passwordHash });
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE Users SET IsActive = 0 WHERE Id = @Id",
            new { Id = id });
            
        return rows > 0;
    }
}
