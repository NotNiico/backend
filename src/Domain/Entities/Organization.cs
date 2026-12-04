namespace Domain.Entities;

public class Organization
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string Type { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
    public DateTime? ArchivedAt { get; set; }
    public bool CoworkingPublicEnabled { get; set; }
    public bool CheckinEnabled { get; set; }
    public string TimeZoneId { get; set; } = null!;
    public string? Address { get; set; }
    public string? Neighborhood { get; set; }
    public string? City { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public decimal? CommissionPercent { get; set; }
    public int UserCount { get; set; }

    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<Space> Spaces { get; set; } = new List<Space>();
    public ICollection<Resource> Resources { get; set; } = new List<Resource>();
}