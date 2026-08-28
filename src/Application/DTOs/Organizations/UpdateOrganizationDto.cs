namespace Application.DTOs.Organizations;

using System.ComponentModel.DataAnnotations;

public class UpdateOrganizationDto
{
    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = null!;

    [Required]
    [MaxLength(50)]
    public string Type { get; set; } = null!;

    public bool CoworkingPublicEnabled { get; set; }

    public bool CheckinEnabled { get; set; }
}
