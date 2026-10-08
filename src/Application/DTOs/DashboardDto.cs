namespace Application.DTOs;

public class DashboardDto
{
    public TodaySummaryDto Today { get; set; } = new();
    public int PendingApprovals { get; set; }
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
