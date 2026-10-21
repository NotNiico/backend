namespace Application.Earnings;

using Application.Payments;
using Domain.Enums;

public class BalanceRow
{
    public LedgerEntryKind Kind { get; set; }
    public decimal Amount { get; set; }
    public string? ReservationStatus { get; set; }
    public DateTime? StartTime { get; set; }
}

public sealed record EarningsBalance(decimal Pending, decimal Available)
{
    public decimal Total => Pending + Available;

    public static EarningsBalance Compute(IEnumerable<BalanceRow> rows, DateTime utcNow)
    {
        var list = rows.ToList();
        var pending = list
            .Where(r => r.Kind == LedgerEntryKind.Sale && StillRefundable(r, utcNow))
            .Sum(r => r.Amount);

        return new EarningsBalance(pending, list.Sum(r => r.Amount) - pending);
    }

    private static bool StillRefundable(BalanceRow row, DateTime utcNow) =>
        row.ReservationStatus == "Pending" ||
        (row.ReservationStatus == "Confirmed" &&
         row.StartTime is DateTime start &&
         CancellationPolicy.RefundsIfCancelledAt(start, utcNow));
}
