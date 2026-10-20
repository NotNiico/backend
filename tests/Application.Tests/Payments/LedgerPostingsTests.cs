namespace Application.Tests.Payments;

using Application.Payments;
using Domain.Entities;
using Domain.Enums;
using Xunit;

public class LedgerPostingsTests
{
    private static readonly DateTime At = new(2026, 10, 20, 15, 0, 0, DateTimeKind.Utc);

    private static Payment Payment(decimal amount, decimal? commission = null) => new()
    {
        Id = 7,
        OrganizationId = 3,
        ReservationId = 42,
        Amount = amount,
        Currency = "ARS",
        CommissionAmount = commission,
    };

    [Fact]
    public void A_sale_credits_the_net_to_the_organization_and_the_commission_to_the_platform()
    {
        var payment = Payment(10000m);
        var entries = LedgerPostings.ForSale(payment, PlatformFee.Split(10000m, 15m), At);

        var sale = Assert.Single(entries, e => e.Kind == LedgerEntryKind.Sale);
        var commission = Assert.Single(entries, e => e.Kind == LedgerEntryKind.Commission);

        Assert.Equal(LedgerAccount.Organization, sale.Account);
        Assert.Equal(8500m, sale.Amount);
        Assert.Equal(LedgerAccount.Platform, commission.Account);
        Assert.Equal(1500m, commission.Amount);
    }

    [Theory]
    [InlineData(10000, 15)]
    [InlineData(1001, 15)]
    [InlineData(8000, 0)]
    public void A_sale_adds_up_to_the_amount_paid(decimal amount, decimal percent)
    {
        var entries = LedgerPostings.ForSale(Payment(amount), PlatformFee.Split(amount, percent), At);

        Assert.Equal(amount, entries.Sum(e => e.Amount));
    }

    [Fact]
    public void A_refund_reverses_both_sides_of_the_sale()
    {
        var payment = Payment(10000m, commission: 1500m);
        var sale = LedgerPostings.ForSale(payment, PlatformFee.Split(10000m, 15m), At);
        var refund = LedgerPostings.ForRefund(payment, At.AddDays(1));

        Assert.Equal(-8500m, Assert.Single(refund, e => e.Kind == LedgerEntryKind.Refund).Amount);
        Assert.Equal(-1500m, Assert.Single(refund, e => e.Kind == LedgerEntryKind.CommissionReversal).Amount);

        foreach (var account in Enum.GetValues<LedgerAccount>())
            Assert.Equal(0m, sale.Concat(refund).Where(e => e.Account == account).Sum(e => e.Amount));
    }

    [Fact]
    public void A_refund_uses_the_frozen_commission_and_not_the_current_percent()
    {
        var refund = LedgerPostings.ForRefund(Payment(10000m, commission: 1000m), At);

        Assert.Equal(-9000m, Assert.Single(refund, e => e.Kind == LedgerEntryKind.Refund).Amount);
        Assert.Equal(-1000m, Assert.Single(refund, e => e.Kind == LedgerEntryKind.CommissionReversal).Amount);
    }

    [Fact]
    public void A_refund_without_a_frozen_commission_is_rejected()
    {
        Assert.Throws<InvalidOperationException>(() => LedgerPostings.ForRefund(Payment(10000m), At));
    }

    [Fact]
    public void Entries_carry_the_payment_reservation_organization_and_date()
    {
        var entries = LedgerPostings.ForSale(Payment(10000m), PlatformFee.Split(10000m, 15m), At);

        Assert.All(entries, e =>
        {
            Assert.Equal(7, e.PaymentId);
            Assert.Equal(42, e.ReservationId);
            Assert.Equal(3, e.OrganizationId);
            Assert.Equal("ARS", e.Currency);
            Assert.Equal(At, e.OccurredAt);
            Assert.False(string.IsNullOrWhiteSpace(e.Description));
        });
    }
}
