namespace Application.Earnings;

public class PlatformEarningsRow
{
    public int OrganizationId { get; set; }
    public string OrganizationName { get; set; } = null!;
    public bool CoworkingPublicEnabled { get; set; }
    public decimal? CommissionPercent { get; set; }
    public bool HasPayoutAccount { get; set; }
    public decimal Charged { get; set; }
    public decimal Refunded { get; set; }
    public decimal Commission { get; set; }
    public decimal CommissionAllTime { get; set; }
    public decimal OrganizationBalance { get; set; }
}
