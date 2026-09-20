namespace Application.DTOs;

public class SpaceDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int Capacity { get; set; }
    public string Type { get; set; } = null!;
    public bool HasProjector { get; set; }
    public bool HasSound { get; set; }
    public bool IsCoworking { get; set; }
    public bool RequiresApproval { get; set; }
    public bool IsActive { get; set; }
    public int MinDurationMinutes { get; set; }
    public int MaxDurationMinutes { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<SpaceImageDto> Images { get; set; } = new();
    public List<BusinessHoursDto> BusinessHours { get; set; } = new();
}