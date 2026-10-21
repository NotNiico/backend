namespace Application.Earnings;

using Domain.Enums;

public sealed record EarningsSummary(decimal Charged, decimal Refunded, decimal Commission, decimal Net)
{
    public static EarningsSummary From(IEnumerable<EarningsMovement> movements)
    {
        var list = movements.Where(m => m.Kind is LedgerEntryKind.Sale or LedgerEntryKind.Refund).ToList();

        return new EarningsSummary(
            Charged: list.Where(m => m.Kind == LedgerEntryKind.Sale).Sum(m => m.Gross),
            Refunded: -list.Where(m => m.Kind == LedgerEntryKind.Refund).Sum(m => m.Gross),
            Commission: list.Sum(m => m.Commission),
            Net: list.Sum(m => m.Net));
    }
}
