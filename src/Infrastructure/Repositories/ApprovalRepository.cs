namespace Infrastructure.Repositories;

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

    private const string SelectWithDetails = @"
        SELECT a.Id, a.ReservationId, a.ApproverId, a.Status, a.Comments, a.DecidedAt, a.CreatedAt,
               ap.Id, ap.FullName
        FROM Approvals a
        INNER JOIN Reservations r ON a.ReservationId = r.Id
        INNER JOIN Users u ON r.UserId = u.Id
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
            $"{SelectWithDetails} WHERE a.Id = @Id AND u.OrganizationId = @OrgId",
            Map,
            new { Id = id, OrgId = organizationId },
            splitOn: "Id");

        return rows.FirstOrDefault();
    }

    public async Task<Approval?> GetByReservationIdAsync(int reservationId, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync<Approval, User, Approval>(
            $"{SelectWithDetails} WHERE a.ReservationId = @ReservationId AND u.OrganizationId = @OrgId",
            Map,
            new { ReservationId = reservationId, OrgId = organizationId },
            splitOn: "Id");

        return rows.FirstOrDefault();
    }

    public async Task<IEnumerable<Approval>> GetAllByOrganizationAsync(int organizationId, string? status = null)
    {
        using var conn = CreateConnection();
        var sql = $"{SelectWithDetails} WHERE u.OrganizationId = @OrgId";
        if (!string.IsNullOrEmpty(status))
            sql += " AND a.Status = @Status";
        sql += " ORDER BY a.CreatedAt DESC";

        return await conn.QueryAsync<Approval, User, Approval>(
            sql,
            Map,
            new { OrgId = organizationId, Status = status },
            splitOn: "Id");
    }

    public async Task<int> CreateAsync(Approval approval)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Approvals (ReservationId, ApproverId, Status, Comments, DecidedAt)
            OUTPUT INSERTED.Id
            VALUES (@ReservationId, @ApproverId, @Status, @Comments, @DecidedAt)", approval);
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
