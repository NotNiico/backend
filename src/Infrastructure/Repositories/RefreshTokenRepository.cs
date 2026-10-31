namespace Infrastructure.Repositories;

using Application.Interfaces;
using Dapper;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly string _connectionString;

    public RefreshTokenRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    public async Task<RefreshToken?> GetByHashAsync(string tokenHash)
    {
        using var conn = CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<RefreshToken>(
            "SELECT Id, UserId, Token AS TokenHash, ExpiresAt, IsRevoked, CreatedAt FROM RefreshTokens WHERE Token = @TokenHash",
            new { TokenHash = tokenHash });
    }

    public async Task<int> CreateAsync(RefreshToken refreshToken)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO RefreshTokens (UserId, Token, ExpiresAt, IsRevoked)
            OUTPUT INSERTED.Id
            VALUES (@UserId, @TokenHash, @ExpiresAt, 0)", refreshToken);
    }

    public async Task<bool> RevokeAsync(string tokenHash)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(
            "UPDATE RefreshTokens SET IsRevoked = 1 WHERE Token = @TokenHash",
            new { TokenHash = tokenHash });
        return rows > 0;
    }

    public async Task RevokeAllByUserAsync(int userId)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE RefreshTokens SET IsRevoked = 1 WHERE UserId = @UserId",
            new { UserId = userId });
    }
}
