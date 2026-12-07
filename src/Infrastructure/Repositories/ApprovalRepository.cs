namespace Infrastructure.Repositories;

using Application.DTOs;
using Application.Interfaces;
using Application.Sorting;
using Dapper;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Text.RegularExpressions;

public class ApprovalRepository : IApprovalRepository
{
    private static readonly Regex ApprovalCode = new(@"^\s*(?:APR-?)?0*(\d{1,9})\s*$", RegexOptions.IgnoreCase);

    private readonly string _connectionString;

    public ApprovalRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    // Incluye la reserva asociada (con su solicitante y el nombre del espacio/recurso)
    // para no tener que cruzar las aprobaciones con reservas desde el clientee.
    private const string SelectWithApprover = $@"
        SELECT a.Id, a.OrganizationId, a.ReservationId, a.ApproverId, a.Status, a.Comments, a.DecidedAt, a.CreatedAt,
               ap.Id, ap.FullName,
               r.Id, r.OrganizationId, r.UserId, r.Type, r.TargetId, r.Quantity,
               r.StartTime, r.EndTime, r.Purpose, r.Status, r.CreatedAt,
               CASE WHEN r.Type = 'Space' THEN s.Name ELSE res.Name END AS TargetName,
               u.Id, u.FullName, u.Email,
               {PaymentSql.Columns}
        FROM Approvals a
        LEFT JOIN Users ap ON a.ApproverId = ap.Id
        INNER JOIN Reservations r ON a.ReservationId = r.Id
        INNER JOIN Users u ON r.UserId = u.Id
        LEFT JOIN Spaces s ON r.Type = 'Space' AND r.TargetId = s.Id
        LEFT JOIN Resources res ON r.Type = 'Resource' AND r.TargetId = res.Id
        LEFT JOIN Payments p ON p.ReservationId = r.Id";

    private const string SplitOn = "Id,Id,Id,Id";

    private static Approval Map(Approval a, User? approver, Reservation reservation, User requester, Payment? payment)
    {
        a.Approver = approver;
        reservation.User = requester;
        reservation.Payment = payment;
        a.Reservation = reservation;
        return a;
    }

    public async Task<Approval?> GetByIdAsync(int id, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync<Approval, User, Reservation, User, Payment, Approval>(
            $"{SelectWithApprover} WHERE a.Id = @Id AND a.OrganizationId = @OrgId",
            Map,
            new { Id = id, OrgId = organizationId },
            splitOn: SplitOn);

        return rows.FirstOrDefault();
    }

    public async Task<Approval?> GetByReservationIdAsync(int reservationId, int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync<Approval, User, Reservation, User, Payment, Approval>(
            $"{SelectWithApprover} WHERE a.ReservationId = @ReservationId AND a.OrganizationId = @OrgId",
            Map,
            new { ReservationId = reservationId, OrgId = organizationId },
            splitOn: SplitOn);

        return rows.FirstOrDefault();
    }

    public async Task<PagedResult<Approval>> GetAllByOrganizationAsync(int organizationId, string? status, string? search, ReservationOrigin? origin, int page, int pageSize, ReservationSort? sort = null)
    {
        var where = $"WHERE a.OrganizationId = @OrgId{PaymentSql.ForOrigin(origin)}";
        if (!string.IsNullOrEmpty(status))
            where += " AND a.Status = @Status";
        if (!string.IsNullOrWhiteSpace(search))
            where += $@" AND (u.FullName {SqlLike.Insensitive} @Search
                OR u.Email {SqlLike.Insensitive} @Search
                OR CASE WHEN r.Type = 'Space' THEN s.Name ELSE res.Name END {SqlLike.Insensitive} @Search
                OR CAST(a.Id AS NVARCHAR(20)) LIKE @Search
                OR a.Id = @CodeId)";

        var p = new
        {
            OrgId = organizationId,
            Status = status,
            Search = string.IsNullOrWhiteSpace(search) ? null : SqlLike.Contains(search),
            CodeId = ApprovalCodeId(search),
            Offset = (page - 1) * pageSize,
            PageSize = pageSize
        };

        using var conn = CreateConnection();
        var total = await conn.ExecuteScalarAsync<int>($@"
            SELECT COUNT(*)
            FROM Approvals a
            INNER JOIN Reservations r ON a.ReservationId = r.Id
            INNER JOIN Users u ON r.UserId = u.Id
            LEFT JOIN Spaces s ON r.Type = 'Space' AND r.TargetId = s.Id
            LEFT JOIN Resources res ON r.Type = 'Resource' AND r.TargetId = res.Id
            LEFT JOIN Payments p ON p.ReservationId = r.Id {where}", p);

        var items = (await conn.QueryAsync<Approval, User, Reservation, User, Payment, Approval>(
            $"{SelectWithApprover} {where} {(sort is null ? "ORDER BY a.CreatedAt DESC, a.Id" : ReservationSortSql.OrderBy(sort))} " +
            "OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",
            Map, p, splitOn: SplitOn)).ToList();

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

    private static int? ApprovalCodeId(string? search) =>
        search is not null && ApprovalCode.Match(search) is { Success: true } match
            ? int.Parse(match.Groups[1].Value)
            : null;
}
