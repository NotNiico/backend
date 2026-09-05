namespace Application.DTOs;

public class DashboardDto
{
    public TodaySummaryDto Today { get; set; } = new();
    public int PendingApprovals { get; set; }
    public int ActiveUsers { get; set; }
    public List<DayReservationDto> TodayReservations { get; set; } = new();
    public List<SpaceRowDto> Spaces { get; set; } = new();
    public DateTime? NextReservationStart { get; set; }
    public DateTime? PreviousReservationStart { get; set; }
    public DateOnly Date { get; set; }
}

public class TodaySummaryDto
{
    public int Total { get; set; }
    public int Confirmed { get; set; }
    public int Pending { get; set; }
    public int Cancelled { get; set; }
    public int Rejected { get; set; }
}

public class DayReservationDto
{
    public int Id { get; set; }
    public string Type { get; set; } = null!;
    public string TargetName { get; set; } = null!;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Status { get; set; } = null!;
    public string UserFullName { get; set; } = null!;
    public int? ApprovalId { get; set; }
}

public class SpaceRowDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
}
