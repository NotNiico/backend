namespace Application.DTOs.Earnings;

using Application.Earnings;

public class PlatformEarningsDto
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public decimal DefaultCommissionPercent { get; set; }
    public decimal Charged { get; set; }
    public decimal Refunded { get; set; }
    public decimal Commission { get; set; }
    public decimal CommissionAllTime { get; set; }
    public IReadOnlyList<PlatformOrganizationEarningsDto> Organizations { get; set; } = [];

    public static PlatformEarningsDto Build(
        IReadOnlyList<PlatformEarningsRow> rows, DateTime from, DateTime to, decimal defaultPercent,
        IReadOnlyDictionary<int, decimal> available) => new()
    {
        From = from,
        To = to,
        DefaultCommissionPercent = defaultPercent,
        Charged = rows.Sum(r => r.Charged),
        Refunded = rows.Sum(r => r.Refunded),
        Commission = rows.Sum(r => r.Commission),
        CommissionAllTime = rows.Sum(r => r.CommissionAllTime),
        Organizations = rows.Select(r => new PlatformOrganizationEarningsDto
        {
            OrganizationId = r.OrganizationId,
            OrganizationName = r.OrganizationName,
            CoworkingPublicEnabled = r.CoworkingPublicEnabled,
            CommissionPercent = r.CommissionPercent,
            EffectiveCommissionPercent = r.CommissionPercent ?? defaultPercent,
            Charged = r.Charged,
            Refunded = r.Refunded,
            Commission = r.Commission,
            CommissionAllTime = r.CommissionAllTime,
            OrganizationBalance = r.OrganizationBalance,
            Available = available.GetValueOrDefault(r.OrganizationId),
            HasPayoutAccount = r.HasPayoutAccount,
        }).ToList(),
    };
}

public class PlatformOrganizationEarningsDto
{
    public int OrganizationId { get; set; }
    public string OrganizationName { get; set; } = null!;
    public bool CoworkingPublicEnabled { get; set; }
    public decimal? CommissionPercent { get; set; }
    public decimal EffectiveCommissionPercent { get; set; }
    public decimal Charged { get; set; }
    public decimal Refunded { get; set; }
    public decimal Commission { get; set; }
    public decimal CommissionAllTime { get; set; }
    public decimal OrganizationBalance { get; set; }
    public decimal Available { get; set; }
    public bool HasPayoutAccount { get; set; }
}
