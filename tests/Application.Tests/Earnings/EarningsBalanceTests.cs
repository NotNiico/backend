namespace Application.Tests.Earnings;

using Application.Earnings;
using Domain.Enums;
using Xunit;

public class EarningsBalanceTests
{
    private static readonly DateTime Now = new(2026, 10, 21, 12, 0, 0, DateTimeKind.Utc);

    private static BalanceRow Sale(decimal amount, string status, DateTime start) =>
        new() { Kind = LedgerEntryKind.Sale, Amount = amount, ReservationStatus = status, StartTime = start };

    private static BalanceRow Refund(decimal amount, string status, DateTime start) =>
        new() { Kind = LedgerEntryKind.Refund, Amount = -amount, ReservationStatus = status, StartTime = start };

    [Fact]
    public void A_confirmed_reservation_more_than_24_hours_away_is_pending()
    {
        var balance = EarningsBalance.Compute([Sale(8500, "Confirmed", Now.AddDays(3))], Now);

        Assert.Equal(8500m, balance.Pending);
        Assert.Equal(0m, balance.Available);
    }

    [Fact]
    public void A_confirmed_reservation_less_than_24_hours_away_is_available()
    {
        var balance = EarningsBalance.Compute([Sale(8500, "Confirmed", Now.AddHours(5))], Now);

        Assert.Equal(0m, balance.Pending);
        Assert.Equal(8500m, balance.Available);
    }

    [Fact]
    public void A_reservation_that_already_happened_is_available()
    {
        var balance = EarningsBalance.Compute([Sale(8500, "Confirmed", Now.AddDays(-2))], Now);

        Assert.Equal(8500m, balance.Available);
    }

    [Fact]
    public void A_request_awaiting_approval_is_pending_even_if_it_starts_soon()
    {
        var balance = EarningsBalance.Compute([Sale(8500, "Pending", Now.AddHours(2))], Now);

        Assert.Equal(8500m, balance.Pending);
    }

    [Fact]
    public void A_late_cancellation_without_refund_is_available()
    {
        var balance = EarningsBalance.Compute([Sale(8500, "Cancelled", Now.AddHours(3))], Now);

        Assert.Equal(8500m, balance.Available);
    }

    [Fact]
    public void A_refunded_sale_nets_to_zero()
    {
        var start = Now.AddDays(3);
        var balance = EarningsBalance.Compute([Sale(8500, "Cancelled", start), Refund(8500, "Cancelled", start)], Now);

        Assert.Equal(0m, balance.Pending);
        Assert.Equal(0m, balance.Available);
    }

    [Fact]
    public void The_example_from_the_plan_splits_seventeen_and_eight_and_a_half_thousand()
    {
        var balance = EarningsBalance.Compute(
        [
            Sale(8500, "Confirmed", Now.AddHours(20)),
            Sale(8500, "Confirmed", Now.AddDays(7)),
            Sale(8500, "Confirmed", Now.AddDays(-1)),
        ], Now);

        Assert.Equal(8500m, balance.Pending);
        Assert.Equal(17000m, balance.Available);
        Assert.Equal(25500m, balance.Total);
    }

    [Fact]
    public void A_payout_lowers_the_available_balance()
    {
        var payout = new BalanceRow { Kind = LedgerEntryKind.Payout, Amount = -8500 };

        var balance = EarningsBalance.Compute([Sale(8500, "Confirmed", Now.AddDays(-1)), payout], Now);

        Assert.Equal(0m, balance.Available);
    }
}
