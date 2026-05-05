namespace Application.DTOs;

public class DashboardDto
{
    public TodaySummaryDto Today { get; set; } = new();
    public int PendingApprovals { get; set; }
    public int ActiveUsers { get; set; }
    public List<UpcomingReservationDto> UpcomingReservations { get; set; } = new();
}

public class TodaySummaryDto
{
    public int Total { get; set; }
    public int Confirmed { get; set; }
    public int Pending { get; set; }
    public int Cancelled { get; set; }
}

public class UpcomingReservationDto
{
    public int Id { get; set; }
    public string Type { get; set; } = null!;
    public string TargetName { get; set; } = null!;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Status { get; set; } = null!;
    public string UserFullName { get; set; } = null!;
}
