namespace Application.Subscriptions;

using Domain.Entities;

public static class SubscriptionPricing
{
    public static decimal EffectivePrice(Subscription s) =>
        s.IsComplimentary ? 0 : s.CustomMonthlyPrice ?? s.Plan.MonthlyPrice;

    public static decimal Prorate(decimal currentPrice, decimal newPrice, DateTime periodStartUtc, DateTime periodEndUtc, DateTime utcNow)
    {
        if (newPrice <= currentPrice || utcNow >= periodEndUtc) return 0;

        var total = (periodEndUtc - periodStartUtc).TotalSeconds;
        if (total <= 0) return 0;

        var remaining = (periodEndUtc - (utcNow < periodStartUtc ? periodStartUtc : utcNow)).TotalSeconds;
        var amount = (newPrice - currentPrice) * (decimal)(remaining / total);
        return Math.Round(amount, 0, MidpointRounding.AwayFromZero);
    }
}
