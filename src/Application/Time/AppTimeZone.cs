namespace Application.Time;

public static class AppTimeZone
{
    public const string DefaultId = "America/Argentina/Buenos_Aires";

    public static bool IsValidId(string? id) => TryFind(id, out _);

    public static TimeZoneInfo Resolve(string? id)
    {
        if (TryFind(id, out var zone)) return zone;
        if (TryFind(DefaultId, out var fallback)) return fallback;
        return TimeZoneInfo.Utc;
    }

    public static DateTime ToLocal(DateTime utc, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);

    public static DateTime ToUtc(DateTime localWallClock, TimeZoneInfo zone)
    {
        var local = DateTime.SpecifyKind(localWallClock, DateTimeKind.Unspecified);
        if (zone.IsInvalidTime(local)) local = local.AddHours(1);
        return TimeZoneInfo.ConvertTimeToUtc(local, zone);
    }

    private static bool TryFind(string? id, out TimeZoneInfo zone)
    {
        if (!string.IsNullOrWhiteSpace(id))
        {
            try
            {
                zone = TimeZoneInfo.FindSystemTimeZoneById(id);
                return true;
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                // fallback
            }
        }

        zone = TimeZoneInfo.Utc;
        return false;
    }
}
