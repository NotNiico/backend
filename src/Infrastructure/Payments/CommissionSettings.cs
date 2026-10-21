namespace Infrastructure.Payments;

using System.Globalization;
using Application.Payments;
using Microsoft.Extensions.Configuration;

public static class CommissionSettings
{
    public static decimal DefaultPercent(IConfiguration config) =>
        decimal.TryParse(config["Payments:DefaultCommissionPercent"], NumberStyles.Number, CultureInfo.InvariantCulture, out var percent)
        && PlatformFee.IsValidPercent(percent)
            ? percent
            : PlatformFee.DefaultPercent;
}
