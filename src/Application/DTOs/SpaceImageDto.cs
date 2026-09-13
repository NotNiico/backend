namespace Application.DTOs;

public class SpaceImageDto
{
    public int Id { get; set; }
    public string Url { get; set; } = null!;
    public string ThumbnailUrl { get; set; } = null!;
    public int SortOrder { get; set; }
}
