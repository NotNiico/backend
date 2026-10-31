namespace Application.Tests.Scheduling;

using Application.Scheduling;
using Xunit;

public class ReservationWindowTests
{
    private static readonly DateTime Now = new(2026, 10, 28, 12, 0, 0);

    [Fact]
    public void ValidateRange_accepts_a_normal_range()
    {
        Assert.Null(ReservationWindow.ValidateRange(Now, Now.AddDays(7)));
    }

    [Fact]
    public void ValidateRange_accepts_exactly_ninety_days()
    {
        Assert.Null(ReservationWindow.ValidateRange(Now, Now.AddDays(90)));
    }

    [Fact]
    public void ValidateRange_rejects_more_than_ninety_days()
    {
        Assert.Equal(
            "El rango máximo permitido es de 90 días.",
            ReservationWindow.ValidateRange(Now, Now.AddDays(90).AddMinutes(1)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-60)]
    public void ValidateRange_rejects_from_not_before_to(int minutes)
    {
        Assert.Equal(
            "El parámetro 'from' debe ser anterior a 'to'.",
            ReservationWindow.ValidateRange(Now, Now.AddMinutes(minutes)));
    }

    [Fact]
    public void ValidateAdvance_accepts_a_future_start()
    {
        Assert.Null(ReservationWindow.ValidateAdvance(Now.AddDays(3), Now));
    }

    [Fact]
    public void ValidateAdvance_accepts_starting_right_now()
    {
        Assert.Null(ReservationWindow.ValidateAdvance(Now, Now));
    }

    [Fact]
    public void ValidateAdvance_rejects_the_past()
    {
        Assert.Equal(
            "No se puede reservar en el pasado.",
            ReservationWindow.ValidateAdvance(Now.AddMinutes(-1), Now));
    }

    [Fact]
    public void ValidateAdvance_accepts_exactly_ninety_days_ahead()
    {
        Assert.Null(ReservationWindow.ValidateAdvance(Now.AddDays(90), Now));
    }

    [Fact]
    public void ValidateAdvance_rejects_more_than_ninety_days_ahead()
    {
        Assert.Equal(
            "No se puede reservar con más de 90 días de anticipación.",
            ReservationWindow.ValidateAdvance(Now.AddDays(90).AddMinutes(1), Now));
    }

    private static string? Checkin(int minutesFromStart) =>
        ReservationWindow.ValidateCheckin(Now, Now.AddHours(2), Now.AddMinutes(minutesFromStart));

    [Theory]
    [InlineData(-15)]
    [InlineData(-5)]
    [InlineData(0)]
    [InlineData(60)]
    [InlineData(120)]
    public void ValidateCheckin_accepts_from_fifteen_minutes_before_until_the_end(int minutesFromStart)
    {
        Assert.Null(Checkin(minutesFromStart));
    }

    [Theory]
    [InlineData(-16)]
    [InlineData(-24 * 60)]
    public void ValidateCheckin_rejects_too_early(int minutesFromStart)
    {
        Assert.Equal("El check-in solo está disponible 15 minutos antes del inicio.", Checkin(minutesFromStart));
    }

    [Theory]
    [InlineData(121)]
    [InlineData(24 * 60)]
    public void ValidateCheckin_rejects_after_the_end(int minutesFromStart)
    {
        Assert.Equal("La reserva ya finalizó.", Checkin(minutesFromStart));
    }
}
