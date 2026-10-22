namespace Application.Payouts;

using System.Globalization;
using Application.Time;

public sealed record PayoutPeriod(DateTime From, DateTime To, DateTime LocalMonthStart);

public static class PayoutSchedule
{
    public const int CutoffHour = 6;

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("es-AR");

    public static DateTime CutoffUtc(int year, int month, TimeZoneInfo zone) =>
        AppTimeZone.ToUtc(new DateTime(year, month, 1, CutoffHour, 0, 0), zone);

    public static PayoutPeriod LatestDuePeriod(TimeZoneInfo zone, DateTime utcNow)
    {
        var local = AppTimeZone.ToLocal(utcNow, zone);
        var thisMonth = new DateTime(local.Year, local.Month, 1);
        var cutoffPassed = utcNow >= CutoffUtc(thisMonth.Year, thisMonth.Month, zone);
        var periodStart = thisMonth.AddMonths(cutoffPassed ? -1 : -2);

        return new PayoutPeriod(
            AppTimeZone.ToUtc(periodStart, zone),
            AppTimeZone.ToUtc(periodStart.AddMonths(1), zone),
            periodStart);
    }

    public static DateTime NextCutoffUtc(TimeZoneInfo zone, DateTime utcNow)
    {
        var local = AppTimeZone.ToLocal(utcNow, zone);
        var thisCutoff = CutoffUtc(local.Year, local.Month, zone);
        if (utcNow < thisCutoff) return thisCutoff;

        var next = new DateTime(local.Year, local.Month, 1).AddMonths(1);
        return CutoffUtc(next.Year, next.Month, zone);
    }

    public static string MonthLabel(DateTime localMonthStart) =>
        localMonthStart.ToString("MMMM 'de' yyyy", Culture);
}
