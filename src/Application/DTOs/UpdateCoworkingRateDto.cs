namespace Application.DTOs;

using System.ComponentModel.DataAnnotations;

public class UpdateCoworkingRateDto
{
    [Required]
    [MaxLength(50)]
    public string Period { get; set; } = null!;

    [Range(0.01, double.MaxValue)]
    public decimal Price { get; set; }

    [Required]
    [MaxLength(10)]
    public string Currency { get; set; } = "ARS";

    public bool IsActive { get; set; }
}
