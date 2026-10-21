namespace Application.Payments;

using Application.Pricing;
using Domain.Entities;

public sealed record FeeSplit(decimal Percent, decimal Commission, decimal Net);

public static class PlatformFee
{
    public const decimal DefaultPercent = 15m;
    public const decimal MaxPercent = 30m;

    public static bool IsValidPercent(decimal percent) => percent >= 0 && percent <= MaxPercent;

    public static decimal Resolve(Organization? organization, decimal defaultPercent) =>
        organization?.CommissionPercent ?? defaultPercent;

    public static FeeSplit Split(decimal amount, decimal percent)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (!IsValidPercent(percent)) throw new ArgumentOutOfRangeException(nameof(percent));

        var commission = CoworkingPricing.RoundPesos(amount * percent / 100m);
        return new FeeSplit(percent, commission, amount - commission);
    }
}
