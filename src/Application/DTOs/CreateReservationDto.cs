namespace Application.DTOs;

public class CreateReservationDto
{
    public int? SpaceId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string? Purpose { get; set; }
    public List<CreateReservationResourceDto> Resources { get; set; } = new();
}
