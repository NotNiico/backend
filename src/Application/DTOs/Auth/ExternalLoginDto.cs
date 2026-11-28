namespace Application.DTOs.Auth;

using System.ComponentModel.DataAnnotations;

public class ExternalLoginDto
{
    [Required]
    public string Provider { get; set; } = null!;

    [Required]
    public string IdToken { get; set; } = null!;
}
