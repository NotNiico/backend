namespace Application.DTOs.Auth;

using System.ComponentModel.DataAnnotations;
using Application.Validation;

public class RegisterExternalDto
{
    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = null!;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = null!;

    [Required]
    [StringLength(PasswordRules.MaxLength, MinimumLength = PasswordRules.MinLength, ErrorMessage = PasswordRules.LengthMessage)]
    public string Password { get; set; } = null!;
}
