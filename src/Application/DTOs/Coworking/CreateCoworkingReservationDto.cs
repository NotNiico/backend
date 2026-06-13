namespace Application.DTOs.Coworking;

using System.ComponentModel.DataAnnotations;

public class CreateCoworkingReservationDto
{
    [Range(1, int.MaxValue)]
    public int SpaceId { get; set; }

    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }

    [MaxLength(500)]
    public string? Purpose { get; set; }
}
