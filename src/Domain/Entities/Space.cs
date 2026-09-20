namespace Domain.Entities;
public class Space
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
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
    public string? OrganizationName { get; set; }

    public Organization Organization { get; set; } = null!;
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public ICollection<CoworkingRate> Rates { get; set; } = new List<CoworkingRate>();
    public ICollection<SpaceImage> Images { get; set; } = new List<SpaceImage>();
    public ICollection<BusinessHours> BusinessHours { get; set; } = new List<BusinessHours>();
}