namespace Application.DTOs.Auth;

using System.ComponentModel.DataAnnotations;
using Application.Validation;

public class ActivateAccountDto
{
    [Required]
    public string Token { get; set; } = null!;

    [Required]
    [StringLength(PasswordRules.MaxLength, MinimumLength = PasswordRules.MinLength, ErrorMessage = PasswordRules.LengthMessage)]
    public string NewPassword { get; set; } = null!;
}
