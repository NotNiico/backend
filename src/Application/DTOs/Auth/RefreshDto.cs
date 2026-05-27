namespace Application.DTOs.Auth;

using System.ComponentModel.DataAnnotations;

public class RefreshDto
{
    [Required]
    public string RefreshToken { get; set; } = null!;
}
