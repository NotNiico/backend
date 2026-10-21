namespace Application.Tests.Payments;

using Application.Payments;
using Domain.Entities;
using Xunit;

public class PlatformFeeTests
{
    [Fact]
    public void Splits_ten_thousand_at_the_default_percent()
    {
        var split = PlatformFee.Split(10000m, PlatformFee.DefaultPercent);

        Assert.Equal(1500m, split.Commission);
        Assert.Equal(8500m, split.Net);
        Assert.Equal(15m, split.Percent);
    }

    [Fact]
    public void Rounds_the_commission_to_whole_pesos()
    {
        var split = PlatformFee.Split(1001m, 15m);

        Assert.Equal(150m, split.Commission);
        Assert.Equal(851m, split.Net);
    }

    [Theory]
    [InlineData(1010, 152)]
    [InlineData(1030, 155)]
    [InlineData(990, 149)]
    public void Rounds_half_away_from_zero(decimal amount, decimal expectedCommission)
    {
        Assert.Equal(expectedCommission, PlatformFee.Split(amount, 15m).Commission);
    }

    [Theory]
    [InlineData(1, 10)]
    [InlineData(333, 15)]
    [InlineData(1001, 7.5)]
    [InlineData(48750, 12.5)]
    [InlineData(10000, 30)]
    public void Commission_plus_net_is_always_the_amount(decimal amount, decimal percent)
    {
        var split = PlatformFee.Split(amount, percent);

        Assert.Equal(amount, split.Commission + split.Net);
        Assert.Equal(0, split.Commission % 1);
    }

    [Fact]
    public void Zero_percent_keeps_everything_for_the_organization()
    {
        var split = PlatformFee.Split(8000m, 0m);

        Assert.Equal(0m, split.Commission);
        Assert.Equal(8000m, split.Net);
    }

    [Fact]
    public void Zero_amount_has_no_commission()
    {
        var split = PlatformFee.Split(0m, 15m);

        Assert.Equal(0m, split.Commission);
        Assert.Equal(0m, split.Net);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(30.01)]
    [InlineData(100)]
    public void Rejects_a_percent_out_of_range(decimal percent)
    {
        Assert.False(PlatformFee.IsValidPercent(percent));
        Assert.Throws<ArgumentOutOfRangeException>(() => PlatformFee.Split(1000m, percent));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(15)]
    [InlineData(30)]
    public void Accepts_a_percent_inside_the_range(decimal percent)
    {
        Assert.True(PlatformFee.IsValidPercent(percent));
    }

    [Fact]
    public void Rejects_a_negative_amount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PlatformFee.Split(-1m, 15m));
    }

    [Fact]
    public void Uses_the_organization_percent_when_it_has_one()
    {
        var org = new Organization { CommissionPercent = 10m };

        Assert.Equal(10m, PlatformFee.Resolve(org, 15m));
    }

    [Fact]
    public void Falls_back_to_the_default_when_the_organization_has_none()
    {
        Assert.Equal(15m, PlatformFee.Resolve(new Organization(), 15m));
        Assert.Equal(15m, PlatformFee.Resolve(null, 15m));
    }

    [Fact]
    public void A_zero_percent_organization_is_not_replaced_by_the_default()
    {
        var org = new Organization { CommissionPercent = 0m };

        Assert.Equal(0m, PlatformFee.Resolve(org, 15m));
    }
}
