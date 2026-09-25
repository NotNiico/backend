namespace Application.DTOs.Coworking;

using Domain.Entities;

public class PaymentSummaryDto
{
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "ARS";
    public string Status { get; set; } = null!;

    public static PaymentSummaryDto From(Payment p) => new()
    {
        Amount = p.Amount,
        Currency = p.Currency,
        Status = p.Status.ToString(),
    };
}

public class CoworkingReservationDto : ReservationDto
{
    public DateTime? HoldUntil { get; set; }
    public PaymentSummaryDto? Payment { get; set; }

    public static CoworkingReservationDto From(Reservation r, Payment? payment) => new()
    {
        Id = r.Id,
        UserId = r.UserId,
        UserFullName = r.User?.FullName,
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
    };
}
