namespace Application.Tests.Earnings;

using Application.Earnings;
using Domain.Enums;
using Xunit;

public class EarningsSummaryTests
{
    private static EarningsMovement Sale(decimal gross, decimal commission) =>
        new() { Kind = LedgerEntryKind.Sale, Gross = gross, Commission = commission, Net = gross - commission };

    private static EarningsMovement Refund(decimal gross, decimal commission) =>
        new() { Kind = LedgerEntryKind.Refund, Gross = -gross, Commission = -commission, Net = -(gross - commission) };

    [Fact]
    public void Adds_up_charged_commission_and_net()
    {
        var summary = EarningsSummary.From([Sale(10000, 1500), Sale(4000, 600)]);

        Assert.Equal(14000m, summary.Charged);
        Assert.Equal(2100m, summary.Commission);
        Assert.Equal(11900m, summary.Net);
        Assert.Equal(0m, summary.Refunded);
    }

    [Fact]
    public void A_refund_shows_as_refunded_and_takes_back_commission_and_net()
    {
        var summary = EarningsSummary.From([Sale(10000, 1500), Sale(4000, 600), Refund(4000, 600)]);

        Assert.Equal(14000m, summary.Charged);
        Assert.Equal(4000m, summary.Refunded);
        Assert.Equal(1500m, summary.Commission);
        Assert.Equal(8500m, summary.Net);
    }

    [Fact]
    public void Payouts_do_not_change_what_was_earned()
    {
        var payout = new EarningsMovement { Kind = LedgerEntryKind.Payout, Gross = -8500, Net = -8500 };

        var summary = EarningsSummary.From([Sale(10000, 1500), payout]);

        Assert.Equal(8500m, summary.Net);
    }

    [Fact]
    public void No_movements_is_all_zero()
    {
        Assert.Equal(new EarningsSummary(0, 0, 0, 0), EarningsSummary.From([]));
    }
}
