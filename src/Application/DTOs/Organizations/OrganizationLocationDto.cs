namespace Application.DTOs.Organizations;

using System.ComponentModel.DataAnnotations;

public class OrganizationLocationDto
{
    [MaxLength(200)]
    public string? Address { get; set; }

    [MaxLength(80)]
    public string? Neighborhood { get; set; }

    [MaxLength(80)]
    public string? City { get; set; }

    public decimal? Latitude { get; set; }

    public decimal? Longitude { get; set; }
}
