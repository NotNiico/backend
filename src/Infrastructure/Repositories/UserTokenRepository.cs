namespace Infrastructure.Repositories;

using Application.Interfaces;
using Dapper;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class UserTokenRepository : IUserTokenRepository
{
    private readonly string _connectionString;

    public UserTokenRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    private const string SelectToken =
        "SELECT Id, UserId, Purpose, TokenHash, NewEmail, ExpiresAt, CreatedAt, UsedAt FROM UserTokens";

    public async Task IssueAsync(int userId, UserTokenPurpose purpose, string tokenHash, DateTime expiresAt, string? newEmail = null)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(@"
            DELETE FROM UserTokens WHERE UserId = @UserId AND Purpose = @Purpose;
            INSERT INTO UserTokens (UserId, Purpose, TokenHash, NewEmail, ExpiresAt)
            VALUES (@UserId, @Purpose, @TokenHash, @NewEmail, @ExpiresAt);",
            new { UserId = userId, Purpose = purpose.ToString(), TokenHash = tokenHash, NewEmail = newEmail, ExpiresAt = expiresAt });
    }

    public async Task<UserToken?> GetUnusedAsync(string tokenHash, UserTokenPurpose purpose)
    {
        using var conn = CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<UserToken>(
            $"{SelectToken} WHERE TokenHash = @TokenHash AND Purpose = @Purpose AND UsedAt IS NULL",
            new { TokenHash = tokenHash, Purpose = purpose.ToString() });
    }

    public async Task<UserToken?> GetUnusedByUserAsync(int userId, UserTokenPurpose purpose)
    {
        using var conn = CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<UserToken>(
            $"{SelectToken} WHERE UserId = @UserId AND Purpose = @Purpose AND UsedAt IS NULL ORDER BY CreatedAt DESC",
            new { UserId = userId, Purpose = purpose.ToString() });
    }

    public async Task<bool> MarkUsedAsync(int id, DateTime usedAt)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE UserTokens SET UsedAt = @UsedAt WHERE Id = @Id AND UsedAt IS NULL",
            new { Id = id, UsedAt = usedAt });
        return rows > 0;
    }

    public async Task DeleteByUserAsync(int userId, UserTokenPurpose purpose)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "DELETE FROM UserTokens WHERE UserId = @UserId AND Purpose = @Purpose",
            new { UserId = userId, Purpose = purpose.ToString() });
    }
}
