namespace Application.Subscriptions;

using Domain.Entities;

public static class PlanChange
{
    public static Plan? EntryPlan(IEnumerable<Plan> plans) =>
        plans
            .Where(p => p.IsActive && p.TrialDays is null)
            .OrderBy(p => p.MonthlyPrice)
            .ThenBy(p => p.SortOrder)
            .FirstOrDefault();

    public static IReadOnlyList<string> LostFeatures(Plan from, Plan to)
    {
        var lost = new List<string>();
        if (from.CoworkingEnabled && !to.CoworkingEnabled) lost.Add("el coworking público");
        if (from.CheckinEnabled && !to.CheckinEnabled) lost.Add("el check-in");
        if (from.ReportsEnabled && !to.ReportsEnabled) lost.Add("los reportes de utilización");
        return lost;
    }

    public static IReadOnlyList<string> ExceededLimits(Plan plan, PlanUsage usage)
    {
        var exceeded = new List<string>();
        if (plan.MaxSpaces is int spaces && usage.Spaces > spaces)
            exceeded.Add($"{usage.Spaces} espacios activos de {spaces}");
        if (plan.MaxResources is int resources && usage.Resources > resources)
            exceeded.Add($"{usage.Resources} recursos activos de {resources}");
        if (plan.MaxUsers is int users && usage.Users > users)
            exceeded.Add($"{usage.Users} usuarios de {users}");
        return exceeded;
    }

    public static string JoinSpanish(IReadOnlyList<string> items) => items.Count switch
    {
        0 => "",
        1 => items[0],
        _ => $"{string.Join(", ", items.Take(items.Count - 1))} y {items[^1]}"
    };
}
