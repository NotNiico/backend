namespace Application.DTOs.Coworking;

using Application.Payments;
using Domain.Entities;
using Domain.Enums;

public class PaymentSummaryDto
{
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "ARS";
    public string Status { get; set; } = null!;
    public string? CardBrand { get; set; }
    public string? CardLast4 { get; set; }
    public string? ProviderPaymentId { get; set; }
    public string? StatusDetail { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime? RefundedAt { get; set; }

    public static PaymentSummaryDto From(Payment p) => new()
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
    };
}

public class CoworkingReservationDto : ReservationDto
{
    public DateTime? HoldUntil { get; set; }
    public PaymentSummaryDto? Payment { get; set; }
    public bool RefundsIfCancelledNow { get; set; }

    public static CoworkingReservationDto From(Reservation r, Payment? payment, DateTime utcNow) => new()
    {
        Id = r.Id,
        UserId = r.UserId,
        UserFullName = r.User?.FullName,
        UserEmail = r.User?.Email,
        IsCoworking = payment is not null,
        Type = r.Type,
        TargetId = r.TargetId,
        TargetName = r.TargetName,
        Quantity = r.Quantity,
        StartTime = r.StartTime,
        EndTime = r.EndTime,
        Purpose = r.Purpose,
        Status = r.Status,
        CreatedAt = r.CreatedAt,
        HasCheckin = r.HasCheckin,
        ApprovalComments = r.Approval?.Comments,
        ApprovalDecidedAt = r.Approval?.DecidedAt,
        ApproverName = r.Approval?.Approver?.FullName,
        HoldUntil = r.HoldUntil,
        Payment = payment is null ? null : PaymentSummaryDto.From(payment),
        RefundsIfCancelledNow = payment is { Status: PaymentStatus.Approved } &&
                                CancellationPolicy.RefundsIfCancelled(r.Status, r.StartTime, utcNow),
    };
}
