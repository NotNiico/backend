namespace Application.DTOs;

using Domain.Enums;

public class CreateReservationDto
{
    public ReservationType Type { get; set; }
    public int TargetId { get; set; }
    public int? Quantity { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string? Purpose { get; set; }
}
