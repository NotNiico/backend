namespace Application.Earnings;

using Application.Time;

public static class EarningsPeriod
{
    public const int MaxDays = 366;

    public static (DateTime From, DateTime To) CurrentMonth(TimeZoneInfo zone, DateTime utcNow)
    {
        var local = AppTimeZone.ToLocal(utcNow, zone);
        var start = new DateTime(local.Year, local.Month, 1);
        return (AppTimeZone.ToUtc(start, zone), AppTimeZone.ToUtc(start.AddMonths(1), zone));
    }

    public static string? Validate(DateTime from, DateTime to)
    {
        if (from >= to) return "El parámetro 'from' debe ser anterior a 'to'.";
        if ((to - from).TotalDays > MaxDays) return $"El rango máximo permitido es de {MaxDays} días.";
        return null;
    }
}
