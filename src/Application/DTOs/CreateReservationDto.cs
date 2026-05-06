namespace Application.DTOs;

using System.ComponentModel.DataAnnotations;
using Domain.Enums;

public class CreateReservationDto
{
    public ReservationType Type { get; set; }

    [Range(1, int.MaxValue)]
    public int TargetId { get; set; }

    [Range(1, 100000)]
    public int? Quantity { get; set; }

    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }

    [MaxLength(500)]
    public string? Purpose { get; set; }
}
