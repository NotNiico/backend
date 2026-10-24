namespace Application.DTOs;

using Domain.Enums;

public class ApprovalDto
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public int? ApproverId { get; set; }
    public string? ApproverName { get; set; }
    public string Status { get; set; } = null!;
    public string? Comments { get; set; }
    public DateTime? DecidedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? RequesterName { get; set; }
    public string? RequesterEmail { get; set; }
    public bool IsCoworking { get; set; }
    public ReservationPaymentDto? Payment { get; set; }
    public ReservationType ReservationType { get; set; }
    public string? TargetName { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int? Quantity { get; set; }
}
