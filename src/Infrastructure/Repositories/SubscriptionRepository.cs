namespace Infrastructure.Repositories;

using System.Data;
using Application.Interfaces;
using Application.Subscriptions;
using Dapper;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class SubscriptionRepository : ISubscriptionRepository
{
    private readonly string _connectionString;

    public SubscriptionRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    private const string SelectWithPlans = @"
        SELECT s.Id, s.OrganizationId, s.PlanId, s.Status, s.CurrentPeriodStart, s.CurrentPeriodEnd, s.TrialEndsAt,
               s.PendingPlanId, s.CancelAtPeriodEnd, s.IsComplimentary, s.CustomMonthlyPrice, s.SuspendedAt,
               s.SuspensionReason, s.CreatedAt, s.UpdatedAt, s.CardBrand, s.CardLast4, s.CardToken,
               p.Id, p.Code, p.Name, p.MonthlyPrice, p.Currency, p.MaxSpaces, p.MaxResources, p.MaxUsers,
               p.CoworkingEnabled, p.CheckinEnabled, p.ReportsEnabled, p.TrialDays, p.SortOrder, p.IsActive, p.UpdatedAt,
               pp.Id, pp.Code, pp.Name, pp.MonthlyPrice, pp.Currency, pp.MaxSpaces, pp.MaxResources, pp.MaxUsers,
               pp.CoworkingEnabled, pp.CheckinEnabled, pp.ReportsEnabled, pp.TrialDays, pp.SortOrder, pp.IsActive, pp.UpdatedAt
        FROM Subscriptions s
        INNER JOIN Plans p ON p.Id = s.PlanId
        LEFT JOIN Plans pp ON pp.Id = s.PendingPlanId";

    private static Subscription Map(Subscription subscription, Plan plan, Plan? pendingPlan)
    {
        subscription.Plan = plan;
        subscription.PendingPlan = pendingPlan;
        return subscription;
    }

    public async Task<Subscription?> GetByOrganizationAsync(int organizationId)
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync<Subscription, Plan, Plan?, Subscription>(
            $"{SelectWithPlans} WHERE s.OrganizationId = @OrgId",
            Map, new { OrgId = organizationId }, splitOn: "Id,Id");
        return rows.FirstOrDefault();
    }

    public async Task<IEnumerable<Subscription>> GetAllAsync()
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<Subscription, Plan, Plan?, Subscription>(
            SelectWithPlans, Map, splitOn: "Id,Id");
    }

    public async Task SaveAsync(Subscription subscription, SubscriptionEvent? change)
    {
        using var conn = CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();

        await conn.ExecuteAsync(@"
            UPDATE Subscriptions
            SET PlanId = @PlanId, Status = @Status, CurrentPeriodStart = @CurrentPeriodStart,
                CurrentPeriodEnd = @CurrentPeriodEnd, TrialEndsAt = @TrialEndsAt, PendingPlanId = @PendingPlanId,
                CancelAtPeriodEnd = @CancelAtPeriodEnd, IsComplimentary = @IsComplimentary,
                CustomMonthlyPrice = @CustomMonthlyPrice, SuspendedAt = @SuspendedAt,
                SuspensionReason = @SuspensionReason, CardBrand = @CardBrand, CardLast4 = @CardLast4,
                CardToken = @CardToken, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id",
            new
            {
                subscription.Id,
                subscription.PlanId,
                Status = subscription.Status.ToString(),
                subscription.CurrentPeriodStart,
                subscription.CurrentPeriodEnd,
                subscription.TrialEndsAt,
                subscription.PendingPlanId,
                subscription.CancelAtPeriodEnd,
                subscription.IsComplimentary,
                subscription.CustomMonthlyPrice,
                subscription.SuspendedAt,
                SuspensionReason = subscription.SuspensionReason?.ToString(),
                subscription.CardBrand,
                subscription.CardLast4,
                subscription.CardToken
            },
            tx);

        if (change is not null)
        {
            change.SubscriptionId = subscription.Id;
            await InsertEventAsync(conn, tx, change);
        }

        await tx.CommitAsync();
    }

    internal static async Task<int> InsertAsync(
        SqlConnection conn, IDbTransaction tx, Subscription subscription, SubscriptionEvent created)
    {
        subscription.Id = await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO Subscriptions
                (OrganizationId, PlanId, Status, CurrentPeriodStart, CurrentPeriodEnd, TrialEndsAt,
                 IsComplimentary, CustomMonthlyPrice)
            OUTPUT INSERTED.Id
            VALUES
                (@OrganizationId, @PlanId, @Status, @CurrentPeriodStart, @CurrentPeriodEnd, @TrialEndsAt,
                 @IsComplimentary, @CustomMonthlyPrice)",
            new
            {
                subscription.OrganizationId,
                subscription.PlanId,
                Status = subscription.Status.ToString(),
                subscription.CurrentPeriodStart,
                subscription.CurrentPeriodEnd,
                subscription.TrialEndsAt,
                subscription.IsComplimentary,
                subscription.CustomMonthlyPrice
            },
            tx);

        created.SubscriptionId = subscription.Id;
        await InsertEventAsync(conn, tx, created);
        return subscription.Id;
    }

    private static Task InsertEventAsync(SqlConnection conn, IDbTransaction tx, SubscriptionEvent change) =>
        conn.ExecuteAsync(@"
            INSERT INTO SubscriptionEvents (SubscriptionId, Kind, FromPlanId, ToPlanId, Note, CreatedByUserId)
            VALUES (@SubscriptionId, @Kind, @FromPlanId, @ToPlanId, @Note, @CreatedByUserId)",
            new
            {
                change.SubscriptionId,
                Kind = change.Kind.ToString(),
                change.FromPlanId,
                change.ToPlanId,
                change.Note,
                change.CreatedByUserId
            },
            tx);

    public async Task<IEnumerable<SubscriptionEvent>> GetEventsAsync(int subscriptionId)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<SubscriptionEvent>(@"
            SELECT e.Id, e.SubscriptionId, e.Kind, e.FromPlanId, e.ToPlanId, e.Note, e.CreatedByUserId, e.CreatedAt,
                   fp.Name AS FromPlanName, tp.Name AS ToPlanName, u.FullName AS CreatedByName
            FROM SubscriptionEvents e
            LEFT JOIN Plans fp ON fp.Id = e.FromPlanId
            LEFT JOIN Plans tp ON tp.Id = e.ToPlanId
            LEFT JOIN Users u ON u.Id = e.CreatedByUserId
            WHERE e.SubscriptionId = @SubscriptionId
            ORDER BY e.CreatedAt DESC, e.Id DESC",
            new { SubscriptionId = subscriptionId });
    }

    public async Task<bool> HasEventSinceAsync(int subscriptionId, SubscriptionEventKind kind, DateTime sinceUtc)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<bool>(@"
            SELECT CAST(CASE WHEN EXISTS (
                SELECT 1 FROM SubscriptionEvents
                WHERE SubscriptionId = @SubscriptionId AND Kind = @Kind AND CreatedAt >= @Since
            ) THEN 1 ELSE 0 END AS bit)",
            new { SubscriptionId = subscriptionId, Kind = kind.ToString(), Since = sinceUtc });
    }

    public async Task<PlanUsage> GetUsageAsync(int organizationId)
    {
        using var conn = CreateConnection();
        var counts = await conn.QuerySingleAsync<(int Spaces, int Resources, int ActiveUsers, int InvitedUsers)>(@"
            SELECT
                (SELECT COUNT(*) FROM Spaces WHERE OrganizationId = @OrgId AND IsActive = 1),
                (SELECT COUNT(*) FROM Resources WHERE OrganizationId = @OrgId AND IsActive = 1),
                (SELECT COUNT(*) FROM Users u
                 WHERE u.OrganizationId = @OrgId AND u.RoleId IN (@Admin, @Employee) AND u.IsActive = 1),
                (SELECT COUNT(*) FROM Users u
                 WHERE u.OrganizationId = @OrgId AND u.RoleId IN (@Admin, @Employee) AND u.IsActive = 0
                   AND EXISTS (SELECT 1 FROM UserTokens t
                               WHERE t.UserId = u.Id AND t.Purpose = 'Invitation' AND t.UsedAt IS NULL))",
            new
            {
                OrgId = organizationId,
                Admin = (int)RoleType.Administrador,
                Employee = (int)RoleType.Empleado
            });

        return new PlanUsage(counts.Spaces, counts.Resources, counts.ActiveUsers, counts.InvitedUsers);
    }
}
