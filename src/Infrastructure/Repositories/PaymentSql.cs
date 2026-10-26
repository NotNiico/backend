namespace Infrastructure.Repositories;

using Domain.Enums;

internal static class PaymentSql
{
    public const string Columns = @"p.Id, p.OrganizationId, p.ReservationId, p.Amount, p.Currency, p.Status,
            p.ProviderPaymentId, p.StatusDetail, p.CardBrand, p.CardLast4, p.PaidAt,
            p.CommissionPercent, p.CommissionAmount, p.RefundedAt";

    public const string PaidOrInternal = "(p.Id IS NULL OR p.Status IN ('Approved', 'Refunded'))";

    public static string ForOrigin(ReservationOrigin? origin) => origin switch
    {
        ReservationOrigin.Internal => " AND p.Id IS NULL",
        ReservationOrigin.Coworking => " AND p.Id IS NOT NULL",
        _ => ""
    };
}
