namespace Infrastructure.Repositories;

using Application.DTOs;
using Application.Interfaces;
using Dapper;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class ApprovalRepository : IApprovalRepository
{
    private readonly string _connectionString;

    public ApprovalRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    private const string SelectWithApprover = @"
        SELECT a.Id, a.OrganizationId, a.ReservationId, a.ApproverId, a.Status, a.Comments, a.DecidedAt, a.CreatedAt,
               ap.Id, ap.FullName
        FROM Approvals a
        LEFT JOIN Users ap ON a.ApproverId = ap.Id";

    private static Approval Map(Approval a, User? approver)
    {
        a.Approver = approver;
        return a;
    }

    public async Task<Approval?> GetByIdAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync<Approval, User, Approval>(
            $"{SelectWithApprover} WHERE a.Id = @Id AND a.OrganizationId = @OrgId",
            Map,
            new { Id = id, OrgId = organizationId },
            splitOn: "Id");

        return rows.FirstOrDefault();
    }

    public async Task<Approval?> GetByReservationIdAsync(int reservationId, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync<Approval, User, Approval>(
            $"{SelectWithApprover} WHERE a.ReservationId = @ReservationId AND a.OrganizationId = @OrgId",
            Map,
            new { ReservationId = reservationId, OrgId = organizationId },
            splitOn: "Id");

        return rows.FirstOrDefault();
    }

    public async Task<PagedResult<Approval>> GetAllByOrganizationAsync(int organizationId, string? status, int page, int pageSize)
    {
        var where = "WHERE a.OrganizationId = @OrgId";
        if (!string.IsNullOrEmpty(status))
            where += " AND a.Status = @Status";

        var p = new { OrgId = organizationId, Status = status, Offset = (page - 1) * pageSize, PageSize = pageSize };

        using var conn = CreateConnection();
        var total = await conn.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM Approvals a {where}", p);

        var items = (await conn.QueryAsync<Approval, User, Approval>(
            $"{SelectWithApprover} {where} ORDER BY a.CreatedAt DESC " +
            "OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",
            Map, p, splitOn: "Id")).ToList();

        return new PagedResult<Approval> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
    }

    public async Task<int> CreateAsync(Approval approval)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Approvals (OrganizationId, ReservationId, ApproverId, Status, Comments, DecidedAt)
            OUTPUT INSERTED.Id
            VALUES (@OrganizationId, @ReservationId, @ApproverId, @Status, @Comments, @DecidedAt)", approval);
    }

    public async Task<bool> DecideAsync(int id, int approverId, string status, string? comments)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE Approvals
            SET ApproverId = @ApproverId, Status = @Status, Comments = @Comments, DecidedAt = SYSUTCDATETIME()
            WHERE Id = @Id",
            new { Id = id, ApproverId = approverId, Status = status, Comments = comments });

        return rows > 0;
    }
}
