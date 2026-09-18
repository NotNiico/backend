namespace Application.DTOs;

public class BusinessHoursDto
{
    public int DayOfWeek { get; set; }
    public bool IsOpen { get; set; }
    public string OpenTime { get; set; } = null!;
    public string CloseTime { get; set; } = null!;
}
