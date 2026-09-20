namespace Application.DTOs;

using System.ComponentModel.DataAnnotations;

public class UpdateSpaceDto
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = null!;

    [MaxLength(500)]
    public string? Description { get; set; }

    [Range(1, 10000)]
    public int Capacity { get; set; }

    [Required]
    [MaxLength(50)]
    public string Type { get; set; } = null!;

    public bool HasProjector { get; set; }
    public bool HasSound { get; set; }
    public bool IsCoworking { get; set; }
    public bool RequiresApproval { get; set; }
    public bool IsActive { get; set; }

    public int? MinDurationMinutes { get; set; }
    public int? MaxDurationMinutes { get; set; }

    public List<BusinessHoursDto>? BusinessHours { get; set; }
}
