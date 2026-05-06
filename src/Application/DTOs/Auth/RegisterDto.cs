namespace Application.DTOs.Auth;

using System.ComponentModel.DataAnnotations;

public class RegisterDto
{
    [Required]
    [MinLength(2)]
    [MaxLength(100)]
    public string FullName { get; set; } = null!;

    [Required]
    [EmailAddress]
    [MaxLength(150)]
    public string Email { get; set; } = null!;

    [Required]
    [MinLength(6)]
    public string Password { get; set; } = null!;

    [Range(1, int.MaxValue)]
    public int OrganizationId { get; set; }

    [Range(1, int.MaxValue)]
    public int RoleId { get; set; }
}
