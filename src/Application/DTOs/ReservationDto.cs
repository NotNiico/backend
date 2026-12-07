namespace Application.DTOs;

using Domain.Enums;

public class ReservationDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string? UserFullName { get; set; }
    public string? UserEmail { get; set; }
    public bool IsCoworking { get; set; }
    public ReservationType Type { get; set; }
    public int TargetId { get; set; }
    public string? TargetName { get; set; }
    public string? BookingMode { get; set; }
    public int? Quantity { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string? Purpose { get; set; }
    public string Status { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public bool HasCheckin { get; set; }
    public DateTime? CheckedInAt { get; set; }
    public string? ApprovalComments { get; set; }
    public DateTime? ApprovalDecidedAt { get; set; }
    public string? ApproverName { get; set; }
}
