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

    private static readonly string[] DayNames =
        ["domingos", "lunes", "martes", "miércoles", "jueves", "viernes", "sábados"];

    public static string DayName(DayOfWeek day) => DayNames[(int)day];

    public static IReadOnlyList<BusinessHours> Default(int spaceId) =>
        Enum.GetValues<DayOfWeek>()
            .Select(day => new BusinessHours
            {
                SpaceId = spaceId,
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
        int spaceId,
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
                SpaceId = spaceId,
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

    public static string? Validate(
        IEnumerable<BusinessHours> schedule,
        int minDurationMinutes,
        int maxDurationMinutes,
        DateTime localStart,
        DateTime localEnd)
    {
        if (localStart.Date != localEnd.Date)
            return "La reserva tiene que empezar y terminar el mismo día.";

        var day = schedule.FirstOrDefault(h => h.DayOfWeek == localStart.DayOfWeek);

        if (day is null || !day.IsOpen)
            return $"Este espacio no se puede reservar los {DayName(localStart.DayOfWeek)}.";

        var start = TimeOnly.FromDateTime(localStart);
        var end = TimeOnly.FromDateTime(localEnd);

        if (start < day.OpenTime || end > day.CloseTime)
            return $"Los {DayName(localStart.DayOfWeek)} este espacio se puede reservar de "
                 + $"{day.OpenTime.ToString(TimeFormat, CultureInfo.InvariantCulture)} a "
                 + $"{day.CloseTime.ToString(TimeFormat, CultureInfo.InvariantCulture)}.";

        var durationMinutes = (int)(localEnd - localStart).TotalMinutes;

        if (durationMinutes < minDurationMinutes)
            return $"La reserva mínima en este espacio es de {FormatDuration(minDurationMinutes)}.";

        if (durationMinutes > maxDurationMinutes)
            return $"La reserva máxima en este espacio es de {FormatDuration(maxDurationMinutes)}.";

        if (durationMinutes % minDurationMinutes != 0)
            return $"La duración tiene que ser múltiplo de {FormatDuration(minDurationMinutes)}.";

        var offsetFromOpen = (int)(start - day.OpenTime).TotalMinutes;
        if (offsetFromOpen % minDurationMinutes != 0)
            return $"Los horarios de este espacio arrancan cada {FormatDuration(minDurationMinutes)} "
                 + $"desde las {day.OpenTime.ToString(TimeFormat, CultureInfo.InvariantCulture)}.";

        return null;
    }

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
