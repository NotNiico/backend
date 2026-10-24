namespace Application.DTOs;

public class CalendarDto
{
    public string TimeZoneId { get; set; } = null!;
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public List<CalendarReservationDto> Reservations { get; set; } = new();
}

public class CalendarReservationDto
{
    public int Id { get; set; }
    public string Type { get; set; } = null!;
    public int TargetId { get; set; }
    public string TargetName { get; set; } = null!;
    public string? BookingMode { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Status { get; set; } = null!;
    public string UserFullName { get; set; } = null!;
    public int? Quantity { get; set; }
    public string? Purpose { get; set; }
    public int? ApprovalId { get; set; }
    public bool IsCoworking { get; set; }
}
