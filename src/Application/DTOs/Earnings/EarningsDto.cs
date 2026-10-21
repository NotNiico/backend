namespace Application.DTOs.Earnings;

using Application.Earnings;

public class EarningsDto
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public decimal CommissionPercent { get; set; }
    public EarningsSummary Summary { get; set; } = null!;
    public EarningsBalanceDto Balance { get; set; } = null!;
    public IReadOnlyList<EarningsMovement> Movements { get; set; } = [];
}

public class EarningsBalanceDto
{
    public decimal Pending { get; set; }
    public decimal Available { get; set; }
    public decimal Total { get; set; }

    public static EarningsBalanceDto From(EarningsBalance b) => new()
    {
        Pending = b.Pending,
        Available = b.Available,
        Total = b.Total,
    };
}
