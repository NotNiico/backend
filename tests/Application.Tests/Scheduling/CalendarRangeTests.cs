namespace Application.Tests.Scheduling;

using Application.Scheduling;
using Xunit;

public class CalendarRangeTests
{
    private static readonly DateOnly Monday = new(2026, 10, 5);

    [Fact]
    public void SingleDayIsValid()
    {
        Assert.Null(CalendarRange.Validate(Monday, Monday));
        Assert.Equal(1, CalendarRange.Days(Monday, Monday));
    }

    [Fact]
    public void FullWeekIsSevenDays()
    {
        Assert.Null(CalendarRange.Validate(Monday, Monday.AddDays(6)));
        Assert.Equal(7, CalendarRange.Days(Monday, Monday.AddDays(6)));
    }

    [Fact]
    public void SixWeekMonthGridFitsExactly()
    {
        var to = Monday.AddDays(CalendarRange.MaxDays - 1);
        Assert.Null(CalendarRange.Validate(Monday, to));
    }

    [Fact]
    public void OneDayOverTheMaximumIsRejected()
    {
        var to = Monday.AddDays(CalendarRange.MaxDays);
        Assert.Equal("El rango máximo es de 42 días.", CalendarRange.Validate(Monday, to));
    }

    [Fact]
    public void EndBeforeStartIsRejected()
    {
        Assert.Equal(
            "La fecha de fin no puede ser anterior a la de inicio.",
            CalendarRange.Validate(Monday, Monday.AddDays(-1)));
    }
}
