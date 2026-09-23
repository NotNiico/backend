namespace Application.Pricing;

using Domain.Entities;

public sealed record CoworkingQuote
{
    public required int Minutes { get; init; }
    public required decimal HourlyPrice { get; init; }
    public decimal? DailyPrice { get; init; }
    public required decimal HourlySubtotal { get; init; }
    public required decimal Total { get; init; }
    public required string Currency { get; init; }
    public bool DailyCapApplied { get; init; }
    public int? FullDayMinutes { get; init; }
}

public static class CoworkingPricing
{
    public static CoworkingQuote Quote(
        CoworkingRate rate,
        IEnumerable<BusinessHours> schedule,
        DateTime localStart,
        DateTime localEnd)
    {
        var minutes = (int)(localEnd - localStart).TotalMinutes;
        var hourlySubtotal = RoundPesos(rate.HourlyPrice * minutes / 60m);

        var total = hourlySubtotal;
        var capApplied = false;

        if (rate.DailyPrice is decimal daily && daily <= hourlySubtotal)
        {
            total = daily;
            capApplied = true;
        }

        var day = schedule.FirstOrDefault(h => h.DayOfWeek == localStart.DayOfWeek && h.IsOpen);

        return new CoworkingQuote
        {
            Minutes = minutes,
            HourlyPrice = rate.HourlyPrice,
            DailyPrice = rate.DailyPrice,
            HourlySubtotal = hourlySubtotal,
            Total = total,
            Currency = rate.Currency,
            DailyCapApplied = capApplied,
            FullDayMinutes = day is null ? null : (int)(day.CloseTime - day.OpenTime).TotalMinutes,
        };
    }

    public static decimal RoundPesos(decimal amount) =>
        Math.Round(amount, 0, MidpointRounding.AwayFromZero);
}
