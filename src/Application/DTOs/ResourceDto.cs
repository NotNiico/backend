namespace Application.DTOs;

using Domain.Enums;

public class ResourceDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string Category { get; set; } = null!;
    public string? Description { get; set; }
    public int Quantity { get; set; }
    public string? ImageUrl { get; set; }
    public string? ThumbnailUrl { get; set; }
    public bool RequiresApproval { get; set; }
    public bool IsActive { get; set; }
    public BookingMode BookingMode { get; set; }
    public int MinDurationMinutes { get; set; }
    public int MaxDurationMinutes { get; set; }
    public int MinDurationDays { get; set; }
    public int MaxDurationDays { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<BusinessHoursDto> BusinessHours { get; set; } = new();
}
