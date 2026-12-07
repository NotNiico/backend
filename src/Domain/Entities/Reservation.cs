namespace Domain.Entities;

using Domain.Enums;

public class Reservation
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public int UserId { get; set; }
    public ReservationType Type { get; set; }
    public int TargetId { get; set; }
    public int? Quantity { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string? Purpose { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime? HoldUntil { get; set; }
    public DateTime CreatedAt { get; set; }

    public User User { get; set; } = null!;
    public string? TargetName { get; set; }
    public string? BookingMode { get; set; }
    public bool HasCheckin { get; set; }
    public DateTime? CheckedInAt { get; set; }
    public Approval? Approval { get; set; }
    public Checkin? Checkin { get; set; }
    public Payment? Payment { get; set; }
}
