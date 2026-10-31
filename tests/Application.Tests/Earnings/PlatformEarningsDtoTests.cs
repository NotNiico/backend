namespace Application.Tests.Earnings;

using Application.DTOs.Earnings;
using Application.Earnings;
using Xunit;

public class PlatformEarningsDtoTests
{
    private static readonly DateTime From = new(2026, 10, 1, 3, 0, 0);
    private static readonly DateTime To = new(2026, 11, 1, 3, 0, 0);

    private static PlatformEarningsRow Row(int id, decimal? percent, decimal charged, decimal refunded, decimal commission) => new()
    {
        OrganizationId = id,
        OrganizationName = $"Org {id}",
        CoworkingPublicEnabled = true,
        CommissionPercent = percent,
        HasPayoutAccount = id == 1,
        Charged = charged,
        Refunded = refunded,
        Commission = commission,
        CommissionAllTime = commission * 3,
        OrganizationBalance = charged - refunded - commission,
    };

    private static PlatformEarningsDto Build(params PlatformEarningsRow[] rows) =>
        PlatformEarningsDto.Build(rows, From, To, 10m, new Dictionary<int, decimal> { [1] = 7500m });

    [Fact]
    public void Totals_add_up_every_organization()
    {
        var dto = Build(Row(1, 5m, 10000m, 1000m, 450m), Row(2, null, 20000m, 0m, 2000m));

        Assert.Equal(30000m, dto.Charged);
        Assert.Equal(1000m, dto.Refunded);
        Assert.Equal(2450m, dto.Commission);
        Assert.Equal(7350m, dto.CommissionAllTime);
    }

    [Fact]
    public void Carries_the_period_and_the_default_percent()
    {
        var dto = Build();

        Assert.Equal(From, dto.From);
        Assert.Equal(To, dto.To);
        Assert.Equal(10m, dto.DefaultCommissionPercent);
    }

    [Fact]
    public void Effective_percent_is_the_organization_override()
    {
        var org = Build(Row(1, 5m, 10000m, 0m, 500m)).Organizations.Single();

        Assert.Equal(5m, org.CommissionPercent);
        Assert.Equal(5m, org.EffectiveCommissionPercent);
    }

    [Fact]
    public void Effective_percent_falls_back_to_the_default()
    {
        var org = Build(Row(2, null, 10000m, 0m, 1000m)).Organizations.Single();

        Assert.Null(org.CommissionPercent);
        Assert.Equal(10m, org.EffectiveCommissionPercent);
    }

    [Fact]
    public void Effective_percent_keeps_an_explicit_zero()
    {
        var org = Build(Row(3, 0m, 10000m, 0m, 0m)).Organizations.Single();

        Assert.Equal(0m, org.EffectiveCommissionPercent);
    }

    [Fact]
    public void Available_comes_from_the_dictionary_or_is_zero()
    {
        var dto = Build(Row(1, 5m, 10000m, 0m, 500m), Row(2, null, 20000m, 0m, 2000m));

        Assert.Equal(7500m, dto.Organizations.Single(o => o.OrganizationId == 1).Available);
        Assert.Equal(0m, dto.Organizations.Single(o => o.OrganizationId == 2).Available);
    }

    [Fact]
    public void Keeps_the_row_order_and_fields()
    {
        var dto = Build(Row(2, null, 20000m, 0m, 2000m), Row(1, 5m, 10000m, 1000m, 450m));

        Assert.Equal([2, 1], dto.Organizations.Select(o => o.OrganizationId));

        var org = dto.Organizations[1];
        Assert.Equal("Org 1", org.OrganizationName);
        Assert.True(org.HasPayoutAccount);
        Assert.Equal(8550m, org.OrganizationBalance);
    }

    [Fact]
    public void No_rows_means_zero_totals()
    {
        var dto = Build();

        Assert.Empty(dto.Organizations);
        Assert.Equal(0m, dto.Charged);
        Assert.Equal(0m, dto.Commission);
    }
}
