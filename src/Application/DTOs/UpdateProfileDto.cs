namespace Application.DTOs;

using System.ComponentModel.DataAnnotations;
using Application.Validation;

public class UpdateProfileDto
{
    [Required]
    [MinLength(2)]
    [MaxLength(100)]
    public string FullName { get; set; } = null!;

    [Required]
    [EmailAddress]
    [MaxLength(150)]
    public string Email { get; set; } = null!;

    [MaxLength(PasswordRules.MaxLength)]
    public string? CurrentPassword { get; set; }
}
