namespace Domain.Entities;

public class SpaceImage
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public int SpaceId { get; set; }
    public string Url { get; set; } = null!;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }

    public Space Space { get; set; } = null!;
}
