namespace Application.DTOs.Organizations;

using System.ComponentModel.DataAnnotations;

public class CreateOrganizationDto
{
    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = null!;

    [Required]
    [MaxLength(50)]
    public string Type { get; set; } = null!;

    [MaxLength(64)]
    public string? TimeZoneId { get; set; }
}
