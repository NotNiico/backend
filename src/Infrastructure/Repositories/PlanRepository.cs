namespace Infrastructure.Repositories;

using Application.Interfaces;
using Dapper;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class PlanRepository : IPlanRepository
{
    private readonly string _connectionString;

    public PlanRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    private const string Columns = @"
        Id, Code, Name, MonthlyPrice, Currency, MaxSpaces, MaxResources, MaxUsers,
        CoworkingEnabled, CheckinEnabled, ReportsEnabled, TrialDays, SortOrder, IsActive, UpdatedAt";

    public async Task<IEnumerable<Plan>> GetAllAsync(bool includeInactive)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<Plan>(
            $"SELECT {Columns} FROM Plans {(includeInactive ? "" : "WHERE IsActive = 1")} ORDER BY SortOrder, Id");
    }

    public async Task<Plan?> GetByIdAsync(int id)
    {
        using var conn = CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<Plan>(
            $"SELECT {Columns} FROM Plans WHERE Id = @Id", new { Id = id });
    }

    public async Task<Plan?> GetByCodeAsync(string code)
    {
        using var conn = CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<Plan>(
            $"SELECT {Columns} FROM Plans WHERE Code = @Code", new { Code = code });
    }

    public async Task<bool> UpdateAsync(Plan plan)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Plans
            SET Name = @Name, MonthlyPrice = @MonthlyPrice, MaxSpaces = @MaxSpaces, MaxResources = @MaxResources,
                MaxUsers = @MaxUsers, CoworkingEnabled = @CoworkingEnabled, CheckinEnabled = @CheckinEnabled,
                ReportsEnabled = @ReportsEnabled, TrialDays = @TrialDays, SortOrder = @SortOrder,
                IsActive = @IsActive, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id",
            plan);
        return rows > 0;
    }
}
