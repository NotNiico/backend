namespace Application.Payments;

public sealed record CancellationOutcome(bool Refunded, decimal? RefundedAmount)
{
    public static readonly CancellationOutcome WithoutRefund = new(false, null);
}
