namespace Application.DTOs;

public class UpdateCoworkingRateDto
{
    public string Period { get; set; } = null!;
    public decimal Price { get; set; }
    public string Currency { get; set; } = "ARS";
    public bool IsActive { get; set; }
}
