namespace Application.Tests.Payouts;

using Application.Payouts;
using Application.Time;
using Xunit;

public class PayoutScheduleTests
{
    private static readonly TimeZoneInfo BuenosAires = AppTimeZone.Resolve(AppTimeZone.DefaultId);

    private static DateTime Utc(int year, int month, int day, int hour, int minute = 0) =>
        new(year, month, day, hour, minute, 0, DateTimeKind.Utc);

    [Fact]
    public void The_cutoff_is_six_in_the_morning_local_time_of_the_first()
    {
        Assert.Equal(new DateTime(2026, 11, 1, 9, 0, 0), PayoutSchedule.CutoffUtc(2026, 11, BuenosAires));
    }

    [Fact]
    public void After_the_cutoff_the_previous_month_is_due()
    {
        var period = PayoutSchedule.LatestDuePeriod(BuenosAires, Utc(2026, 11, 1, 9, 0));

        Assert.Equal(new DateTime(2026, 10, 1, 3, 0, 0), period.From);
        Assert.Equal(new DateTime(2026, 11, 1, 3, 0, 0), period.To);
        Assert.Equal(new DateTime(2026, 10, 1), period.LocalMonthStart);
    }

    [Fact]
    public void Before_the_cutoff_the_month_before_is_still_the_latest_due()
    {
        var period = PayoutSchedule.LatestDuePeriod(BuenosAires, Utc(2026, 11, 1, 8, 59));

        Assert.Equal(new DateTime(2026, 9, 1), period.LocalMonthStart);
    }

    [Fact]
    public void Mid_month_the_previous_month_is_due()
    {
        var period = PayoutSchedule.LatestDuePeriod(BuenosAires, Utc(2026, 10, 22, 15, 0));

        Assert.Equal(new DateTime(2026, 9, 1), period.LocalMonthStart);
        Assert.Equal(new DateTime(2026, 10, 1, 3, 0, 0), period.To);
    }

    [Fact]
    public void January_looks_back_to_december_of_the_previous_year()
    {
        var period = PayoutSchedule.LatestDuePeriod(BuenosAires, Utc(2027, 1, 5, 12, 0));

        Assert.Equal(new DateTime(2026, 12, 1), period.LocalMonthStart);
    }

    [Fact]
    public void The_next_cutoff_is_this_month_until_it_passes()
    {
        Assert.Equal(new DateTime(2026, 11, 1, 9, 0, 0), PayoutSchedule.NextCutoffUtc(BuenosAires, Utc(2026, 10, 22, 15, 0)));
        Assert.Equal(new DateTime(2026, 11, 1, 9, 0, 0), PayoutSchedule.NextCutoffUtc(BuenosAires, Utc(2026, 11, 1, 8, 0)));
        Assert.Equal(new DateTime(2026, 12, 1, 9, 0, 0), PayoutSchedule.NextCutoffUtc(BuenosAires, Utc(2026, 11, 1, 9, 0)));
    }

    [Fact]
    public void Labels_the_month_in_spanish()
    {
        Assert.Equal("octubre de 2026", PayoutSchedule.MonthLabel(new DateTime(2026, 10, 1)));
    }
}
