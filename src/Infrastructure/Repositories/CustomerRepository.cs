namespace Infrastructure.Repositories;

using Application.DTOs;
using Application.DTOs.Customers;
using Application.Interfaces;
using Dapper;
using Domain.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class CustomerRepository : ICustomerRepository
{
    private readonly string _connectionString;

    public CustomerRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    private static string Aggregate(string filter) => $@"
        SELECT u.Id AS UserId, u.FullName, u.Email,
               COUNT(*) AS Reservations,
               SUM(CASE WHEN p.Status = 'Approved' THEN p.Amount ELSE 0 END) AS Collected,
               SUM(CASE WHEN p.Status = 'Approved' THEN p.Amount - ISNULL(p.CommissionAmount, 0) ELSE 0 END) AS Net,
               MAX(CASE WHEN r.Status = 'Confirmed' AND r.StartTime <= @Now THEN r.StartTime END) AS LastReservationAt,
               MIN(CASE WHEN r.Status IN ('Pending', 'Confirmed') AND r.StartTime > @Now THEN r.StartTime END) AS NextReservationAt,
               MIN(p.PaidAt) AS CustomerSince
        FROM Reservations r
        INNER JOIN Payments p ON p.ReservationId = r.Id
        INNER JOIN Users u ON u.Id = r.UserId
        WHERE r.OrganizationId = @OrgId
          AND p.Status IN ('Approved', 'Refunded'){filter}
        GROUP BY u.Id, u.FullName, u.Email";

    private static string OrderBy(CustomerSortField sortBy, SortDirection sortDir)
    {
        var dir = sortDir == SortDirection.Asc ? "ASC" : "DESC";
        return sortBy switch
        {
            CustomerSortField.Collected => $"ORDER BY c.Collected {dir}, c.UserId",
            _ => $"ORDER BY CASE WHEN c.LastReservationAt IS NULL THEN 1 ELSE 0 END, c.LastReservationAt {dir}, c.UserId"
        };
    }

    public async Task<PagedResult<CustomerDto>> GetPagedAsync(
        int organizationId, string? search, CustomerSortField sortBy, SortDirection sortDir, DateTime utcNow, int page, int pageSize)
    {
        var filter = string.IsNullOrWhiteSpace(search)
            ? ""
            : $" AND (u.FullName {SqlLike.Insensitive} @Search OR u.Email {SqlLike.Insensitive} @Search)";

        var p = new
        {
            OrgId = organizationId,
            Now = utcNow,
            Search = string.IsNullOrWhiteSpace(search) ? null : SqlLike.Contains(search),
            Offset = (page - 1) * pageSize,
            PageSize = pageSize
        };

        using var conn = CreateConnection();
        var total = await conn.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM ({Aggregate(filter)}) c", p);
        var items = (await conn.QueryAsync<CustomerDto>(
            $"SELECT * FROM ({Aggregate(filter)}) c {OrderBy(sortBy, sortDir)} OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY", p)).ToList();

        return new PagedResult<CustomerDto> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
    }

    public async Task<CustomerDto?> GetByIdAsync(int organizationId, int userId, DateTime utcNow)
    {
        using var conn = CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<CustomerDto>(
            Aggregate(" AND u.Id = @UserId"),
            new { OrgId = organizationId, UserId = userId, Now = utcNow });
    }
}
