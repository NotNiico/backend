namespace Domain.Entities;

using Domain.Enums;

public class Resource
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public string Name { get; set; } = null!;
    public string Category { get; set; } = null!;
    public string? Description { get; set; }
    public int Quantity { get; set; }
    public string? ImageUrl { get; set; }
    public bool RequiresApproval { get; set; }
    public bool IsActive { get; set; }
    public BookingMode BookingMode { get; set; }
    public int MinDurationMinutes { get; set; }
    public int MaxDurationMinutes { get; set; }
    public int MinDurationDays { get; set; }
    public int MaxDurationDays { get; set; }
    public DateTime CreatedAt { get; set; }

    public Organization Organization { get; set; } = null!;
    public ICollection<BusinessHours> BusinessHours { get; set; } = new List<BusinessHours>();
}