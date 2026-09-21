namespace Application.Scheduling;

using System.Globalization;
using Application.DTOs;
using Domain.Entities;

public static class BusinessHoursPolicy
{
    public const string TimeFormat = "HH\\:mm";

    public static readonly TimeOnly DefaultOpen = new(8, 0);
    public static readonly TimeOnly DefaultClose = new(19, 0);

    public const int DefaultMinDurationMinutes = 60;
    public const int DefaultMaxDurationMinutes = 720;
    public const int AbsoluteMinDurationMinutes = 5;
    public const int AbsoluteMaxDurationMinutes = 1440;

    public const int DefaultMinDurationDays = 1;
    public const int DefaultMaxDurationDays = 30;
    public const int AbsoluteMaxDurationDays = 365;

    private static readonly string[] DayNames =
        ["domingos", "lunes", "martes", "miércoles", "jueves", "viernes", "sábados"];

    public static string DayName(DayOfWeek day) => DayNames[(int)day];

    public static IReadOnlyList<BusinessHours> Default(int ownerId) =>
        Enum.GetValues<DayOfWeek>()
            .Select(day => new BusinessHours
            {
                OwnerId = ownerId,
                DayOfWeek = day,
                IsOpen = day != DayOfWeek.Saturday && day != DayOfWeek.Sunday,
                OpenTime = DefaultOpen,
                CloseTime = DefaultClose,
            })
            .ToList();

    public static BusinessHoursDto ToDto(BusinessHours h) => new()
    {
        DayOfWeek = (int)h.DayOfWeek,
        IsOpen = h.IsOpen,
        OpenTime = h.OpenTime.ToString(TimeFormat, CultureInfo.InvariantCulture),
        CloseTime = h.CloseTime.ToString(TimeFormat, CultureInfo.InvariantCulture),
    };

    public static bool TryParse(
        IEnumerable<BusinessHoursDto> dto,
        int ownerId,
        out List<BusinessHours> hours,
        out string? error)
    {
        hours = [];
        error = null;

        foreach (var day in dto)
        {
            if (day.DayOfWeek is < 0 or > 6)
            {
                error = $"Día de la semana inválido: {day.DayOfWeek}.";
                return false;
            }

            if (!TryParseTime(day.OpenTime, out var open) || !TryParseTime(day.CloseTime, out var close))
            {
                error = "Los horarios tienen que venir en formato HH:mm.";
                return false;
            }

            if (open >= close)
            {
                error = $"El horario de los {DayName((DayOfWeek)day.DayOfWeek)} termina antes de empezar.";
                return false;
            }

            hours.Add(new BusinessHours
            {
                OwnerId = ownerId,
                DayOfWeek = (DayOfWeek)day.DayOfWeek,
                IsOpen = day.IsOpen,
                OpenTime = open,
                CloseTime = close,
            });
        }

        if (hours.Select(h => h.DayOfWeek).Distinct().Count() != 7)
        {
            error = "Hay que enviar los 7 días de la semana, sin repetir.";
            return false;
        }

        return true;
    }

    public static string? ValidateDurationLimits(int minMinutes, int maxMinutes)
    {
        if (minMinutes < AbsoluteMinDurationMinutes)
            return $"La duración mínima no puede ser menor a {AbsoluteMinDurationMinutes} minutos.";

        if (maxMinutes > AbsoluteMaxDurationMinutes)
            return "La duración máxima no puede superar las 24 horas.";

        if (maxMinutes < minMinutes)
            return "La duración máxima tiene que ser mayor o igual a la mínima.";

        return null;
    }

    public static string? ValidateDayLimits(int minDays, int maxDays)
    {
        if (minDays < 1)
            return "El préstamo mínimo tiene que ser de al menos 1 día.";

        if (maxDays > AbsoluteMaxDurationDays)
            return "El préstamo máximo no puede superar los 365 días.";

        if (maxDays < minDays)
            return "El préstamo máximo tiene que ser mayor o igual al mínimo.";

        return null;
    }

    public const string SpaceSubject = "este espacio";
    public const string ResourceSubject = "este recurso";

    public static string? Validate(
        IEnumerable<BusinessHours> schedule,
        int minDurationMinutes,
        int maxDurationMinutes,
        DateTime localStart,
        DateTime localEnd,
        string subject = SpaceSubject)
    {
        if (localStart.Date != localEnd.Date)
            return "La reserva tiene que empezar y terminar el mismo día.";

        var day = schedule.FirstOrDefault(h => h.DayOfWeek == localStart.DayOfWeek);

        if (day is null || !day.IsOpen)
            return $"No se puede reservar {subject} los {DayName(localStart.DayOfWeek)}.";

        var start = TimeOnly.FromDateTime(localStart);
        var end = TimeOnly.FromDateTime(localEnd);

        if (start < day.OpenTime || end > day.CloseTime)
            return $"Los {DayName(localStart.DayOfWeek)} {subject} se puede reservar de "
                 + $"{day.OpenTime.ToString(TimeFormat, CultureInfo.InvariantCulture)} a "
                 + $"{day.CloseTime.ToString(TimeFormat, CultureInfo.InvariantCulture)}.";

        var durationMinutes = (int)(localEnd - localStart).TotalMinutes;

        if (durationMinutes < minDurationMinutes)
            return $"La reserva mínima de {subject} es de {FormatDuration(minDurationMinutes)}.";

        if (durationMinutes > maxDurationMinutes)
            return $"La reserva máxima de {subject} es de {FormatDuration(maxDurationMinutes)}.";

        if (durationMinutes % minDurationMinutes != 0)
            return $"La duración tiene que ser múltiplo de {FormatDuration(minDurationMinutes)}.";

        var offsetFromOpen = (int)(start - day.OpenTime).TotalMinutes;
        if (offsetFromOpen % minDurationMinutes != 0)
            return $"Los horarios de {subject} arrancan cada {FormatDuration(minDurationMinutes)} "
                 + $"desde las {day.OpenTime.ToString(TimeFormat, CultureInfo.InvariantCulture)}.";

        return null;
    }

    public static string? ValidateDaily(
        IEnumerable<BusinessHours> schedule,
        int minDays,
        int maxDays,
        DateTime localStart,
        DateTime localEnd)
    {
        var first = schedule.FirstOrDefault(h => h.DayOfWeek == localStart.DayOfWeek);
        var last = schedule.FirstOrDefault(h => h.DayOfWeek == localEnd.DayOfWeek);

        if (first is null || !first.IsOpen)
            return $"No se puede retirar este recurso los {DayName(localStart.DayOfWeek)}.";

        if (last is null || !last.IsOpen)
            return $"No se puede devolver este recurso los {DayName(localEnd.DayOfWeek)}.";

        if (TimeOnly.FromDateTime(localStart) != first.OpenTime)
            return $"El retiro es a las {first.OpenTime.ToString(TimeFormat, CultureInfo.InvariantCulture)}.";

        if (TimeOnly.FromDateTime(localEnd) != last.CloseTime)
            return $"La devolución es a las {last.CloseTime.ToString(TimeFormat, CultureInfo.InvariantCulture)}.";

        var days = (localEnd.Date - localStart.Date).Days + 1;

        if (days < minDays)
            return $"El préstamo mínimo de este recurso es de {FormatDays(minDays)}.";

        if (days > maxDays)
            return $"El préstamo máximo de este recurso es de {FormatDays(maxDays)}.";

        return null;
    }

    public static string FormatDays(int days) => days == 1 ? "1 día" : $"{days} días";

    public static string FormatDuration(int minutes)
    {
        if (minutes % 60 == 0)
            return minutes == 60 ? "1 hora" : $"{minutes / 60} horas";

        if (minutes > 60)
            return $"{minutes / 60} h {minutes % 60} min";

        return $"{minutes} minutos";
    }

    private static bool TryParseTime(string? value, out TimeOnly time) =>
        TimeOnly.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
}
