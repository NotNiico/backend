namespace Application.Reports;

using Domain.Entities;
using Domain.Enums;

public class ReportReservation
{
    public ReservationType Type { get; set; }
    public int TargetId { get; set; }
    public int Quantity { get; set; }
    public int UserId { get; set; }
    public bool IsExternal { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Status { get; set; } = null!;
    public bool HasCheckin { get; set; }
    public DateTime? CheckedInAt { get; set; }
    public string? ApprovalStatus { get; set; }
    public DateTime? ApprovalCreatedAt { get; set; }
    public DateTime? ApprovalDecidedAt { get; set; }
}

public class ReportTarget
{
    public ReservationType Type { get; set; }
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public int Quantity { get; set; } = 1;
    public BookingMode BookingMode { get; set; } = BookingMode.Hourly;
    public IReadOnlyList<BusinessHours> Hours { get; set; } = [];
}

public sealed record ReportData(
    IReadOnlyList<ReportReservation> Reservations,
    IReadOnlyList<ReportTarget> Targets,
    int ActiveUsers);
