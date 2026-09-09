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
    public DateTime CreatedAt { get; set; }
    public int UserCount { get; set; }
}
