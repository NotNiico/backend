namespace Application.DTOs.Reports;

public class OccupancyReportDto
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public string TimeZoneId { get; set; } = null!;
    public OccupancySummaryDto Summary { get; set; } = null!;
    public List<TargetOccupancyDto> Spaces { get; set; } = [];
    public List<TargetOccupancyDto> Resources { get; set; } = [];
    public List<PeakHourDto> PeakHours { get; set; } = [];
    public string TrendGranularity { get; set; } = null!;
    public List<TrendBucketDto> Trend { get; set; } = [];
    public ApprovalOutcomesDto Approvals { get; set; } = null!;
    public CoworkingShareDto? Coworking { get; set; }
}

public class OccupancySummaryDto
{
    public double? SpaceOccupancy { get; set; }
    public double ReservedHours { get; set; }
    public double AvailableHours { get; set; }
    public int TotalReservations { get; set; }
    public int Completed { get; set; }
    public int Scheduled { get; set; }
    public int Cancelled { get; set; }
    public double CancellationRate { get; set; }
    public AttendanceDto? Attendance { get; set; }
    public int ActiveUsers { get; set; }
    public int UsersWhoBooked { get; set; }
}

public class AttendanceDto
{
    public int Expected { get; set; }
    public int Attended { get; set; }
    public int NoShows { get; set; }
    public double Rate { get; set; }
    public double LostHours { get; set; }
}

public class TargetOccupancyDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public bool IsActive { get; set; }
    public string Unit { get; set; } = null!;
    public double Available { get; set; }
    public double Reserved { get; set; }
    public double? Occupancy { get; set; }
    public int Reservations { get; set; }
    public int NoShows { get; set; }
    public int Cancellations { get; set; }
}

public class PeakHourDto
{
    public int DayOfWeek { get; set; }
    public int Hour { get; set; }
    public double Hours { get; set; }
}

public class TrendBucketDto
{
    public DateOnly Start { get; set; }
    public int Confirmed { get; set; }
    public int Pending { get; set; }
    public int Cancelled { get; set; }
    public int Rejected { get; set; }
    public int Expired { get; set; }
}

public class ApprovalOutcomesDto
{
    public int Approved { get; set; }
    public int Rejected { get; set; }
    public int Expired { get; set; }
    public int Pending { get; set; }
    public double? ApprovalRate { get; set; }
    public double? MedianResponseMinutes { get; set; }
}

public class CoworkingShareDto
{
    public double Hours { get; set; }
    public double Share { get; set; }
    public int Reservations { get; set; }
}
