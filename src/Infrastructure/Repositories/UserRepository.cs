namespace Infrastructure.Repositories;

using Microsoft.Data.SqlClient;
using System.Data;
using Application.Interfaces;
using Domain.Entities;
using Microsoft.Extensions.Configuration;

public class UserRepository : IUserRepository
{
    private readonly string _connectionString;

    public UserRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    public async Task<User?> GetByIdAsync(int id)
    {
        using var conn = CreateConnection();
        await conn.OpenAsync();

        using var cmd = new SqlCommand(@"
            SELECT u.Id, u.OrganizationId, u.RoleId, u.Email, u.PasswordHash, 
                   u.FullName, u.CreatedAt, u.IsActive, r.Name as RoleName
            FROM Users u
            INNER JOIN Roles r ON u.RoleId = r.Id
            WHERE u.Id = @Id", conn);

        cmd.Parameters.AddWithValue("@Id", id);

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
            return MapUser(reader);

        return null;
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        using var conn = CreateConnection();
        await conn.OpenAsync();

        using var cmd = new SqlCommand(@"
            SELECT u.Id, u.OrganizationId, u.RoleId, u.Email, u.PasswordHash, 
                   u.FullName, u.CreatedAt, u.IsActive, r.Name as RoleName
            FROM Users u
            INNER JOIN Roles r ON u.RoleId = r.Id
            WHERE u.Email = @Email", conn);

        cmd.Parameters.AddWithValue("@Email", email);

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
            return MapUser(reader);

        return null;
    }

    public async Task<IEnumerable<User>> GetAllByOrganizationAsync(int organizationId)
    {
        var users = new List<User>();
        using var conn = CreateConnection();
        await conn.OpenAsync();

        using var cmd = new SqlCommand(@"
            SELECT u.Id, u.OrganizationId, u.RoleId, u.Email, u.PasswordHash, 
                   u.FullName, u.CreatedAt, u.IsActive, r.Name as RoleName
            FROM Users u
            INNER JOIN Roles r ON u.RoleId = r.Id
            WHERE u.OrganizationId = @OrgId
            ORDER BY u.FullName", conn);

        cmd.Parameters.AddWithValue("@OrgId", organizationId);

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            users.Add(MapUser(reader));

        return users;
    }

    public async Task<int> CreateAsync(User user)
    {
        using var conn = CreateConnection();
        await conn.OpenAsync();

        using var cmd = new SqlCommand(@"
            INSERT INTO Users (OrganizationId, RoleId, Email, PasswordHash, FullName, IsActive)
            OUTPUT INSERTED.Id
            VALUES (@OrgId, @RoleId, @Email, @PasswordHash, @FullName, 1)", conn);

        cmd.Parameters.AddWithValue("@OrgId", user.OrganizationId);
        cmd.Parameters.AddWithValue("@RoleId", user.RoleId);
        cmd.Parameters.AddWithValue("@Email", user.Email);
        cmd.Parameters.AddWithValue("@PasswordHash", user.PasswordHash);
        cmd.Parameters.AddWithValue("@FullName", user.FullName);

        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<bool> UpdateAsync(User user)
    {
        using var conn = CreateConnection();
        await conn.OpenAsync();

        using var cmd = new SqlCommand(@"
            UPDATE Users 
            SET FullName = @FullName, Email = @Email, RoleId = @RoleId, IsActive = @IsActive
            WHERE Id = @Id", conn);

        cmd.Parameters.AddWithValue("@Id", user.Id);
        cmd.Parameters.AddWithValue("@FullName", user.FullName);
        cmd.Parameters.AddWithValue("@Email", user.Email);
        cmd.Parameters.AddWithValue("@RoleId", user.RoleId);
        cmd.Parameters.AddWithValue("@IsActive", user.IsActive);

        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var conn = CreateConnection();
        await conn.OpenAsync();

        using var cmd = new SqlCommand(
            "UPDATE Users SET IsActive = 0 WHERE Id = @Id", conn);

        cmd.Parameters.AddWithValue("@Id", id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    private static User MapUser(SqlDataReader reader) => new()
    {
        Id = reader.GetInt32("Id"),
        OrganizationId = reader.GetInt32("OrganizationId"),
        RoleId = reader.GetInt32("RoleId"),
        Email = reader.GetString("Email"),
        PasswordHash = reader.GetString("PasswordHash"),
        FullName = reader.GetString("FullName"),
        CreatedAt = reader.GetDateTime("CreatedAt"),
        IsActive = reader.GetBoolean("IsActive"),
        Role = new Role { Name = reader.GetString("RoleName") }
    };
}