namespace Application.DTOs;

public class CoworkingRateDto
{
    public int Id { get; set; }
    public int SpaceId { get; set; }
    public string? SpaceName { get; set; }
    public string Period { get; set; } = null!;
    public decimal Price { get; set; }
    public string Currency { get; set; } = "ARS";
    public bool IsActive { get; set; }
}
