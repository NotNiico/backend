namespace Application.DTOs.Auth;

using System.ComponentModel.DataAnnotations;

public class ActivateAccountDto
{
    [Required]
    public string Token { get; set; } = null!;

    [Required]
    [MinLength(8)]
    public string NewPassword { get; set; } = null!;
}
