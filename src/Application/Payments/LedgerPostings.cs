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

    public static LedgerEntry ForPayout(Payout payout, string description)
    {
        if (payout.Id <= 0) throw new InvalidOperationException("La liquidación tiene que estar guardada antes de su asiento.");
        if (payout.Amount <= 0) throw new InvalidOperationException("Una liquidación tiene que ser por un monto positivo.");

        return new LedgerEntry
        {
            OrganizationId = payout.OrganizationId,
            PayoutId = payout.Id,
            Account = LedgerAccount.Organization,
            Kind = LedgerEntryKind.Payout,
            Amount = -payout.Amount,
            Currency = payout.Currency,
            Description = description,
            OccurredAt = payout.CreatedAt,
        };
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
