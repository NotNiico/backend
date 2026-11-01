namespace Application.Subscriptions;

public enum PlanLimit
{
    Spaces,
    Resources,
    Users
}

public sealed record PlanUsage(int Spaces, int Resources, int ActiveUsers, int InvitedUsers)
{
    public int Users => ActiveUsers + InvitedUsers;
}

public sealed record PlanAssignment(
    int PlanId,
    bool IsComplimentary,
    decimal? CustomMonthlyPrice);
