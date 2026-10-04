namespace Application.Scheduling;

public static class CalendarRange
{
    public const int MaxDays = 42;

    public static string? Validate(DateOnly from, DateOnly to)
    {
        if (to < from)
            return "La fecha de fin no puede ser anterior a la de inicio.";

        if (Days(from, to) > MaxDays)
            return $"El rango máximo es de {MaxDays} días.";

        return null;
    }

    public static int Days(DateOnly from, DateOnly to) => to.DayNumber - from.DayNumber + 1;
}
