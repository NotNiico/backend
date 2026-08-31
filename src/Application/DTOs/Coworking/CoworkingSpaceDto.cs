namespace Application.DTOs.Coworking;

public class CoworkingSpaceDto
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public string OrganizationName { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int Capacity { get; set; }
    public string Type { get; set; } = null!;
    public bool HasProjector { get; set; }
    public bool HasSound { get; set; }
    public bool RequiresApproval { get; set; }
    public List<SpaceImageDto> Images { get; set; } = new();
}
