namespace Application.DTOs;

using Domain.Entities;

public class ReservationWithPaymentDto : ReservationDto
{
    public ReservationPaymentDto? Payment { get; set; }

    public static ReservationWithPaymentDto From(Reservation r) => new()
    {
        Id = r.Id,
        UserId = r.UserId,
        UserFullName = r.User?.FullName,
        UserEmail = r.User?.Email,
        IsCoworking = r.Payment is not null,
        Payment = r.Payment is null ? null : ReservationPaymentDto.From(r.Payment),
        Type = r.Type,
        TargetId = r.TargetId,
        TargetName = r.TargetName,
        BookingMode = r.BookingMode,
        Quantity = r.Quantity,
        StartTime = r.StartTime,
        EndTime = r.EndTime,
        Purpose = r.Purpose,
        Status = r.Status,
        CreatedAt = r.CreatedAt,
        HasCheckin = r.HasCheckin,
        CheckedInAt = r.CheckedInAt,
        ApprovalComments = r.Approval?.Comments,
        ApprovalDecidedAt = r.Approval?.DecidedAt,
        ApproverName = r.Approval?.Approver?.FullName
    };
}
