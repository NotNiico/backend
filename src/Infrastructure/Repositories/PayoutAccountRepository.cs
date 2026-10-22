namespace Infrastructure.Repositories;

using Application.Interfaces;
using Dapper;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class PayoutAccountRepository : IPayoutAccountRepository
{
    private readonly string _connectionString;

    public PayoutAccountRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    private const string SelectColumns = @"
        SELECT Id, OrganizationId, AccountNumber, Alias, HolderName, HolderTaxId,
               IsActive, CreatedAt, CreatedByUserId, DeactivatedAt
        FROM PayoutAccounts";

    public async Task<PayoutAccount?> GetActiveAsync(int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<PayoutAccount>(
            $"{SelectColumns} WHERE OrganizationId = @OrgId AND IsActive = 1",
            new { OrgId = organizationId });
    }

    public async Task<PayoutAccount?> GetByIdAsync(int id)
    {
        using var conn = CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<PayoutAccount>(
            $"{SelectColumns} WHERE Id = @Id",
            new { Id = id });
    }

    public async Task<int> ReplaceActiveAsync(PayoutAccount account, DateTime replacedAt)
    {
        using var conn = CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();

        await conn.ExecuteAsync(@"
            UPDATE PayoutAccounts
            SET IsActive = 0, DeactivatedAt = @ReplacedAt
            WHERE OrganizationId = @OrganizationId AND IsActive = 1",
            new { account.OrganizationId, ReplacedAt = replacedAt },
            tx);

        var id = await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO PayoutAccounts
                (OrganizationId, AccountNumber, Alias, HolderName, HolderTaxId, IsActive, CreatedAt, CreatedByUserId)
            OUTPUT INSERTED.Id
            VALUES
                (@OrganizationId, @AccountNumber, @Alias, @HolderName, @HolderTaxId, 1, @CreatedAt, @CreatedByUserId)",
            new
            {
                account.OrganizationId,
                account.AccountNumber,
                account.Alias,
                account.HolderName,
                account.HolderTaxId,
                CreatedAt = replacedAt,
                account.CreatedByUserId
            },
            tx);

        await tx.CommitAsync();
        return id;
    }
}
