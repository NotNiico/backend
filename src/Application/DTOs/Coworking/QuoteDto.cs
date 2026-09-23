namespace Application.DTOs.Coworking;

using Application.Pricing;

public class QuoteDto
{
    public int SpaceId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int Minutes { get; set; }
    public decimal HourlyPrice { get; set; }
    public decimal? DailyPrice { get; set; }
    public decimal HourlySubtotal { get; set; }
    public decimal Total { get; set; }
    public string Currency { get; set; } = "ARS";
    public bool DailyCapApplied { get; set; }
    public int? FullDayMinutes { get; set; }

    public static QuoteDto From(int spaceId, DateTime start, DateTime end, CoworkingQuote q) => new()
    {
        SpaceId = spaceId,
        StartTime = start,
        EndTime = end,
        Minutes = q.Minutes,
        HourlyPrice = q.HourlyPrice,
        DailyPrice = q.DailyPrice,
        HourlySubtotal = q.HourlySubtotal,
        Total = q.Total,
        Currency = q.Currency,
        DailyCapApplied = q.DailyCapApplied,
        FullDayMinutes = q.FullDayMinutes,
    };
}
