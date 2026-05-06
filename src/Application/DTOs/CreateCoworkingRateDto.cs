namespace Application.DTOs;

using System.ComponentModel.DataAnnotations;

public class CreateCoworkingRateDto
{
    [Range(1, int.MaxValue)]
    public int SpaceId { get; set; }

    [Required]
    [MaxLength(50)]
    public string Period { get; set; } = null!;

    [Range(0.01, double.MaxValue)]
    public decimal Price { get; set; }

    [Required]
    [MaxLength(10)]
    public string Currency { get; set; } = "ARS";
}
