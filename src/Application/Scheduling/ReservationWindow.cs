namespace Application.Scheduling;

public static class ReservationWindow
{
    public const int MaxRangeDays = 90;
    public const int MaxAdvanceDays = 90;
    public static readonly TimeSpan CheckinOpensBefore = TimeSpan.FromMinutes(15);

    public static string? ValidateRange(DateTime from, DateTime to)
    {
        if (from >= to)
            return "El parámetro 'from' debe ser anterior a 'to'.";

        if ((to - from).TotalDays > MaxRangeDays)
            return $"El rango máximo permitido es de {MaxRangeDays} días.";

        return null;
    }

    public static string? ValidateAdvance(DateTime startUtc, DateTime utcNow)
    {
        if (startUtc < utcNow)
            return "No se puede reservar en el pasado.";

        if ((startUtc - utcNow).TotalDays > MaxAdvanceDays)
            return $"No se puede reservar con más de {MaxAdvanceDays} días de anticipación.";

        return null;
    }

    public static string? ValidateCheckin(DateTime startUtc, DateTime endUtc, DateTime utcNow)
    {
        if (utcNow < startUtc - CheckinOpensBefore)
            return "El check-in solo está disponible 15 minutos antes del inicio.";

        if (utcNow > endUtc)
            return "La reserva ya finalizó.";

        return null;
    }
}
