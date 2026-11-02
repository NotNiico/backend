namespace Application.DTOs.Organizations;

using System.ComponentModel.DataAnnotations;

public class CreateOrganizationDto : OrganizationLocationDto
{
    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = null!;

    [Required]
    [MaxLength(50)]
    public string Type { get; set; } = null!;

    public bool CoworkingPublicEnabled { get; set; }

    public bool CheckinEnabled { get; set; }

    [MaxLength(64)]
    public string? TimeZoneId { get; set; }

    [Range(0, 30)]
    public decimal? CommissionPercent { get; set; }

    public int? PlanId { get; set; }
}
