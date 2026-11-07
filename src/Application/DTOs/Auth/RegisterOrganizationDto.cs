namespace Application.DTOs.Auth;

using System.ComponentModel.DataAnnotations;

public class RegisterOrganizationDto
{
    [Required]
    [MaxLength(150)]
    public string OrganizationName { get; set; } = null!;

    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = null!;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = null!;
}
