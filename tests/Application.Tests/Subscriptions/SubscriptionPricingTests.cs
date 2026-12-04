namespace Application.Tests.Subscriptions;

using Application.Subscriptions;
using Domain.Entities;
using Xunit;

public class SubscriptionPricingTests
{
    private static readonly Plan Lite = new() { Name = "Lite", MonthlyPrice = 59900 };

    private static DateTime Utc(int month, int day) => new(2026, month, day, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void The_effective_price_is_the_plan_custom_or_zero_when_complimentary()
    {
        Assert.Equal(59900, SubscriptionPricing.EffectivePrice(new Subscription { Plan = Lite }));
        Assert.Equal(40000, SubscriptionPricing.EffectivePrice(new Subscription { Plan = Lite, CustomMonthlyPrice = 40000 }));
        Assert.Equal(0, SubscriptionPricing.EffectivePrice(new Subscription { Plan = Lite, CustomMonthlyPrice = 40000, IsComplimentary = true }));
    }

    [Fact]
    public void Halfway_through_the_period_half_the_difference_is_charged()
    {
        Assert.Equal(60000, SubscriptionPricing.Prorate(59900, 179900, Utc(11, 1), Utc(12, 1), Utc(11, 16)));
    }

    [Fact]
    public void At_the_start_of_the_period_the_whole_difference_is_charged()
    {
        Assert.Equal(120000, SubscriptionPricing.Prorate(59900, 179900, Utc(11, 1), Utc(12, 1), Utc(11, 1)));
    }

    [Fact]
    public void The_charge_is_rounded_to_whole_pesos()
    {
        var amount = SubscriptionPricing.Prorate(59900, 179900, Utc(11, 1), Utc(12, 1), Utc(11, 2));

        Assert.Equal(116000, amount);
        Assert.Equal(decimal.Truncate(amount), amount);
    }

    [Fact]
    public void Going_down_or_staying_costs_nothing()
    {
        Assert.Equal(0, SubscriptionPricing.Prorate(179900, 59900, Utc(11, 1), Utc(12, 1), Utc(11, 16)));
        Assert.Equal(0, SubscriptionPricing.Prorate(59900, 59900, Utc(11, 1), Utc(12, 1), Utc(11, 16)));
    }

    [Fact]
    public void After_the_period_ends_there_is_nothing_to_prorate()
    {
        Assert.Equal(0, SubscriptionPricing.Prorate(59900, 179900, Utc(11, 1), Utc(12, 1), Utc(12, 2)));
    }
}
