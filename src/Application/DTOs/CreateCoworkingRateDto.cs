namespace Application.DTOs;

public class CreateCoworkingRateDto
{
    public int SpaceId { get; set; }
    public string Period { get; set; } = null!;
    public decimal Price { get; set; }
    public string Currency { get; set; } = "ARS";
}
