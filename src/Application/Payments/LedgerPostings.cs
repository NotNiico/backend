namespace Application.Payments;

using Domain.Entities;
using Domain.Enums;

public static class LedgerPostings
{
    public static IReadOnlyList<LedgerEntry> ForSale(Payment payment, FeeSplit fee, DateTime occurredAt) =>
    [
        Entry(payment, LedgerAccount.Organization, LedgerEntryKind.Sale, fee.Net,
            $"Cobro de la reserva #{payment.ReservationId}", occurredAt),
        Entry(payment, LedgerAccount.Platform, LedgerEntryKind.Commission, fee.Commission,
            $"Comisión de la reserva #{payment.ReservationId}", occurredAt),
    ];

    public static IReadOnlyList<LedgerEntry> ForRefund(Payment payment, DateTime occurredAt)
    {
        var commission = payment.CommissionAmount
            ?? throw new InvalidOperationException($"El pago {payment.Id} no tiene la comisión congelada.");

        return
        [
            Entry(payment, LedgerAccount.Organization, LedgerEntryKind.Refund, -(payment.Amount - commission),
                $"Reembolso de la reserva #{payment.ReservationId}", occurredAt),
            Entry(payment, LedgerAccount.Platform, LedgerEntryKind.CommissionReversal, -commission,
                $"Devolución de la comisión de la reserva #{payment.ReservationId}", occurredAt),
        ];
    }

    private static LedgerEntry Entry(
        Payment payment, LedgerAccount account, LedgerEntryKind kind, decimal amount, string description, DateTime occurredAt) => new()
    {
        OrganizationId = payment.OrganizationId,
        PaymentId = payment.Id,
        ReservationId = payment.ReservationId,
        Account = account,
        Kind = kind,
        Amount = amount,
        Currency = payment.Currency,
        Description = description,
        OccurredAt = occurredAt,
    };
}
