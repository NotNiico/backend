namespace Application.DTOs;

using System.ComponentModel.DataAnnotations;

public class UpdateResourceDto
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = null!;

    [Required]
    [MaxLength(100)]
    public string Category { get; set; } = null!;

    [MaxLength(500)]
    public string? Description { get; set; }

    [Range(1, 100000)]
    public int Quantity { get; set; }

    public bool RequiresApproval { get; set; }
    public bool IsActive { get; set; }
}
