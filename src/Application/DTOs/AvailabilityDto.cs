namespace Application.DTOs;

public class BusySlotDto
{
    public int ReservationId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Status { get; set; } = null!;
    public int? Quantity { get; set; }
}

public class SpaceAvailabilityDto
{
    public int SpaceId { get; set; }
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public List<BusySlotDto> BusySlots { get; set; } = new();
}

public class ResourceAvailabilityDto
{
    public int ResourceId { get; set; }
    public int TotalQuantity { get; set; }
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public List<BusySlotDto> BusySlots { get; set; } = new();
}
