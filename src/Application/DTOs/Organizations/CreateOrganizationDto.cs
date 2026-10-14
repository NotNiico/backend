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

    public bool CoworkingPublicEnabled { get; set; }

    public bool CheckinEnabled { get; set; }

    [MaxLength(64)]
    public string? TimeZoneId { get; set; }

    [MaxLength(200)]
    public string? Address { get; set; }

    [MaxLength(80)]
    public string? Neighborhood { get; set; }

    [MaxLength(80)]
    public string? City { get; set; }

    public decimal? Latitude { get; set; }

    public decimal? Longitude { get; set; }
}
