namespace Application.DTOs;

using Application.DTOs.Coworking;
using Domain.Entities;

public class ReservationPaymentDto : PaymentSummaryDto
{
    public decimal? CommissionPercent { get; set; }
    public decimal? Commission { get; set; }
    public decimal? Net { get; set; }

    public static new ReservationPaymentDto From(Payment p) => new()
    {
        Amount = p.Amount,
        Currency = p.Currency,
        Status = p.Status.ToString(),
        CardBrand = p.CardBrand,
        CardLast4 = p.CardLast4,
        ProviderPaymentId = p.ProviderPaymentId,
        StatusDetail = p.StatusDetail,
        PaidAt = p.PaidAt,
        RefundedAt = p.RefundedAt,
        CommissionPercent = p.CommissionPercent,
        Commission = p.CommissionAmount,
        Net = p.Amount - p.CommissionAmount,
    };
}
