namespace Infrastructure.Repositories;

public static class SubscriptionSql
{
    public const string PlanAllowsCoworking = @"EXISTS (
            SELECT 1 FROM Subscriptions sub
            INNER JOIN Plans pl ON pl.Id = sub.PlanId
            WHERE sub.OrganizationId = o.Id AND pl.CoworkingEnabled = 1
              AND sub.Status IN ('Trial', 'Active', 'PastDue'))";

    public const string CoworkingEnabled = "o.CoworkingPublicEnabled = 1 AND " + PlanAllowsCoworking;

    public const string CoworkingPublished = "o.IsActive = 1 AND " + CoworkingEnabled;
}
