namespace Application.Tests.Pricing;

using Application.Pricing;
using Domain.Entities;
using Xunit;

public class CoworkingPricingTests
{
    private static readonly DateTime Monday9 = new(2026, 9, 28, 9, 0, 0);
    private static readonly DateTime Saturday10 = new(2026, 9, 26, 10, 0, 0);

    private static CoworkingRate Rate(decimal hourly, decimal? daily = null) => new()
    {
        HourlyPrice = hourly,
        DailyPrice = daily,
        Currency = "ARS",
    };

    private static List<BusinessHours> WeekdaysNineToSix() =>
        Enum.GetValues<DayOfWeek>()
            .Select(d => new BusinessHours
            {
                DayOfWeek = d,
                IsOpen = d is not (DayOfWeek.Saturday or DayOfWeek.Sunday),
                OpenTime = new TimeOnly(9, 0),
                CloseTime = new TimeOnly(18, 0),
            })
            .ToList();

    [Fact]
    public void Hourly_only_charges_hours_times_price()
    {
        var quote = CoworkingPricing.Quote(Rate(1000), WeekdaysNineToSix(), Monday9, Monday9.AddHours(3));

        Assert.Equal(180, quote.Minutes);
        Assert.Equal(3000m, quote.HourlySubtotal);
        Assert.Equal(3000m, quote.Total);
        Assert.False(quote.DailyCapApplied);
        Assert.Null(quote.DailyPrice);
    }

    [Fact]
    public void Daily_cap_replaces_hourly_subtotal_when_cheaper()
    {
        var quote = CoworkingPricing.Quote(Rate(1000, 5000), WeekdaysNineToSix(), Monday9, Monday9.AddHours(6));

        Assert.Equal(6000m, quote.HourlySubtotal);
        Assert.Equal(5000m, quote.Total);
        Assert.True(quote.DailyCapApplied);
    }

    [Fact]
    public void Daily_price_is_ignored_when_hourly_is_cheaper()
    {
        var quote = CoworkingPricing.Quote(Rate(1000, 5000), WeekdaysNineToSix(), Monday9, Monday9.AddHours(2));

        Assert.Equal(2000m, quote.Total);
        Assert.False(quote.DailyCapApplied);
        Assert.Equal(5000m, quote.DailyPrice);
    }

    [Fact]
    public void Daily_cap_applies_at_an_exact_tie()
    {
        var quote = CoworkingPricing.Quote(Rate(1000, 5000), WeekdaysNineToSix(), Monday9, Monday9.AddHours(5));

        Assert.Equal(5000m, quote.HourlySubtotal);
        Assert.Equal(5000m, quote.Total);
        Assert.True(quote.DailyCapApplied);
    }

    [Theory]
    [InlineData(90, 1000, 1500)]
    [InlineData(20, 1000, 333)]
    [InlineData(50, 1000, 833)]
    [InlineData(30, 1001, 501)]
    public void Partial_hours_are_prorated_and_rounded_to_whole_pesos(int minutes, decimal hourly, decimal expected)
    {
        var quote = CoworkingPricing.Quote(Rate(hourly), WeekdaysNineToSix(), Monday9, Monday9.AddMinutes(minutes));

        Assert.Equal(expected, quote.Total);
        Assert.Equal(0, quote.Total % 1);
    }

    [Fact]
    public void Full_day_minutes_come_from_that_weekday_schedule()
    {
        var quote = CoworkingPricing.Quote(Rate(1000), WeekdaysNineToSix(), Monday9, Monday9.AddHours(1));

        Assert.Equal(540, quote.FullDayMinutes);
    }

    [Fact]
    public void Full_day_minutes_is_null_when_the_day_is_closed()
    {
        var quote = CoworkingPricing.Quote(Rate(1000), WeekdaysNineToSix(), Saturday10, Saturday10.AddHours(1));

        Assert.Null(quote.FullDayMinutes);
    }

    [Fact]
    public void Currency_passes_through_from_the_rate()
    {
        var quote = CoworkingPricing.Quote(Rate(1000), WeekdaysNineToSix(), Monday9, Monday9.AddHours(1));

        Assert.Equal("ARS", quote.Currency);
    }

    [Theory]
    [InlineData(0.5, 1)]
    [InlineData(1.5, 2)]
    [InlineData(333.33, 333)]
    [InlineData(833.5, 834)]
    [InlineData(1000, 1000)]
    public void RoundPesos_rounds_half_away_from_zero(decimal input, decimal expected)
    {
        Assert.Equal(expected, CoworkingPricing.RoundPesos(input));
    }
}
