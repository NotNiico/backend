namespace Application.Tests.Earnings;

using Application.Earnings;
using Application.Time;
using Xunit;

public class EarningsPeriodTests
{
    private static readonly TimeZoneInfo BuenosAires = AppTimeZone.Resolve(AppTimeZone.DefaultId);

    [Fact]
    public void The_current_month_starts_at_local_midnight_of_the_first_day()
    {
        var (from, to) = EarningsPeriod.CurrentMonth(BuenosAires, new DateTime(2026, 10, 21, 15, 0, 0, DateTimeKind.Utc));

        Assert.Equal(new DateTime(2026, 10, 1, 3, 0, 0), from);
        Assert.Equal(new DateTime(2026, 11, 1, 3, 0, 0), to);
    }

    [Fact]
    public void Early_utc_hours_of_the_first_still_belong_to_the_previous_local_month()
    {
        var (from, to) = EarningsPeriod.CurrentMonth(BuenosAires, new DateTime(2026, 11, 1, 1, 0, 0, DateTimeKind.Utc));

        Assert.Equal(new DateTime(2026, 10, 1, 3, 0, 0), from);
        Assert.Equal(new DateTime(2026, 11, 1, 3, 0, 0), to);
    }

    [Fact]
    public void December_rolls_over_to_january()
    {
        var (_, to) = EarningsPeriod.CurrentMonth(BuenosAires, new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc));

        Assert.Equal(new DateTime(2027, 1, 1, 3, 0, 0), to);
    }

    [Fact]
    public void Rejects_an_empty_or_inverted_range()
    {
        var day = new DateTime(2026, 10, 1);

        Assert.NotNull(EarningsPeriod.Validate(day, day));
        Assert.NotNull(EarningsPeriod.Validate(day.AddDays(1), day));
    }

    [Fact]
    public void Rejects_a_range_longer_than_a_year()
    {
        var from = new DateTime(2026, 1, 1);

        Assert.Null(EarningsPeriod.Validate(from, from.AddDays(EarningsPeriod.MaxDays)));
        Assert.NotNull(EarningsPeriod.Validate(from, from.AddDays(EarningsPeriod.MaxDays + 1)));
    }
}
