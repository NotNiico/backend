namespace Application.DTOs.Organizations;

public class OrganizationDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string Type { get; set; } = null!;
    public bool IsActive { get; set; }
    public bool CoworkingPublicEnabled { get; set; }
    public bool CheckinEnabled { get; set; }
    public string TimeZoneId { get; set; } = null!;
    public string? Address { get; set; }
    public string? Neighborhood { get; set; }
    public string? City { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public DateTime CreatedAt { get; set; }
    public int UserCount { get; set; }
}
