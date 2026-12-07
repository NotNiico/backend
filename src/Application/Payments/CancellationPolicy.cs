namespace Application.Payments;

public static class CancellationPolicy
{
    public static readonly TimeSpan FreeCancellationNotice = TimeSpan.FromHours(24);

    public static bool RefundsIfCancelledAt(DateTime startTimeUtc, DateTime utcNow) =>
        startTimeUtc - utcNow >= FreeCancellationNotice;

    public static bool RefundsIfCancelled(string reservationStatus, DateTime startTimeUtc, DateTime utcNow) =>
        reservationStatus == "Pending" || RefundsIfCancelledAt(startTimeUtc, utcNow);
}
