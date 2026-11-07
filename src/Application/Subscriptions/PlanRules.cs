namespace Application.Subscriptions;

using Application.DTOs.Subscriptions;
using Domain.Entities;

public static class PlanRules
{
    public const string WholePesos = "Los precios van en pesos enteros, sin centavos.";

    public static bool HasCents(decimal value) => value != decimal.Truncate(value);

    public static string? ValidateUpdate(Plan existing, UpdatePlanDto dto)
    {
        if (HasCents(dto.MonthlyPrice))
            return WholePesos;

        var isTrial = existing.TrialDays is not null;
        if (isTrial && dto.TrialDays is null)
            return $"El plan {existing.Name} es la prueba: necesita una cantidad de días.";
        if (!isTrial && dto.TrialDays is not null)
            return "Solo el plan de prueba tiene días de prueba.";

        if (existing.Code == Plan.DemoCode && !dto.IsActive)
            return "La Demo no se puede desactivar: es el plan con el que arrancan las organizaciones nuevas.";

        return null;
    }

    public static string? ValidateAssignment(AssignPlanDto dto) =>
        dto.CustomMonthlyPrice is decimal price && HasCents(price) ? WholePesos : null;

    public static void Apply(Plan plan, UpdatePlanDto dto)
    {
        plan.Name = dto.Name.Trim();
        plan.MonthlyPrice = dto.MonthlyPrice;
        plan.MaxSpaces = dto.MaxSpaces;
        plan.MaxResources = dto.MaxResources;
        plan.MaxUsers = dto.MaxUsers;
        plan.CoworkingEnabled = dto.CoworkingEnabled;
        plan.CheckinEnabled = dto.CheckinEnabled;
        plan.ReportsEnabled = dto.ReportsEnabled;
        plan.TrialDays = dto.TrialDays;
        plan.SortOrder = dto.SortOrder;
        plan.IsActive = dto.IsActive;
    }
}
