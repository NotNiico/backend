namespace Application.Subscriptions;

using Domain.Entities;

public static class PlanLimits
{
    public const string ErrorCode = "plan_limit";

    public static string? Check(Plan plan, PlanLimit limit, PlanUsage usage) => limit switch
    {
        PlanLimit.Spaces => CheckSpaces(plan, usage.Spaces),
        PlanLimit.Resources => CheckResources(plan, usage.Resources),
        PlanLimit.Users => CheckUsers(plan, usage.Users),
        _ => throw new ArgumentOutOfRangeException(nameof(limit))
    };

    public static string? CheckSpaces(Plan plan, int used) =>
        Check(plan, plan.MaxSpaces, used, "espacios activos");

    public static string? CheckResources(Plan plan, int used) =>
        Check(plan, plan.MaxResources, used, "recursos activos");

    public static string? CheckUsers(Plan plan, int used) =>
        Check(plan, plan.MaxUsers, used, "usuarios, contando las invitaciones pendientes");

    public static string? CheckFeatures(Plan plan, bool wasCoworking, bool coworking, bool wasCheckin, bool checkin)
    {
        if (coworking && !wasCoworking && !plan.CoworkingEnabled)
            return $"El plan {plan.Name} no incluye el coworking público.";

        if (checkin && !wasCheckin && !plan.CheckinEnabled)
            return $"El plan {plan.Name} no incluye el check-in.";

        return null;
    }

    private static string? Check(Plan plan, int? max, int used, string what) =>
        max is int limit && used >= limit
            ? $"El plan {plan.Name} permite hasta {limit} {what}. Para sumar más, se puede cambiar de plan desde Mi plan."
            : null;
}
