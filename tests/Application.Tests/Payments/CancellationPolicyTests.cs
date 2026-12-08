namespace Application.Tests.Payments;

using Application.Payments;
using Xunit;

public class CancellationPolicyTests
{
    private static readonly DateTime Start = new(2026, 10, 20, 14, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Refunds_when_cancelled_more_than_24_hours_before()
    {
        Assert.True(CancellationPolicy.RefundsIfCancelledAt(Start, Start.AddDays(-3)));
    }

    [Fact]
    public void Refunds_at_exactly_24_hours_before()
    {
        Assert.True(CancellationPolicy.RefundsIfCancelledAt(Start, Start.AddHours(-24)));
    }

    [Fact]
    public void Does_not_refund_one_second_inside_the_24_hours()
    {
        Assert.False(CancellationPolicy.RefundsIfCancelledAt(Start, Start.AddHours(-24).AddSeconds(1)));
    }

    [Fact]
    public void Does_not_refund_right_before_the_start()
    {
        Assert.False(CancellationPolicy.RefundsIfCancelledAt(Start, Start.AddMinutes(-5)));
    }

    [Fact]
    public void Does_not_refund_after_the_start()
    {
        Assert.False(CancellationPolicy.RefundsIfCancelledAt(Start, Start.AddHours(1)));
    }

    [Fact]
    public void Refunds_a_request_not_yet_approved_inside_the_24_hours()
    {
        Assert.True(CancellationPolicy.RefundsIfCancelled("Pending", Start, Start.AddHours(-20)));
    }

    [Fact]
    public void Does_not_refund_a_confirmed_reservation_inside_the_24_hours()
    {
        Assert.False(CancellationPolicy.RefundsIfCancelled("Confirmed", Start, Start.AddHours(-20)));
    }
}
