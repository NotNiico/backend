namespace Domain.Entities;

public class BusinessHours
{
    public int Id { get; set; }
    public int SpaceId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public bool IsOpen { get; set; }
    public TimeOnly OpenTime { get; set; }
    public TimeOnly CloseTime { get; set; }
}
