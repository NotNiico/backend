namespace Application.DTOs.Auth;

using System.ComponentModel.DataAnnotations;

public class ConfirmEmailDto
{
    [Required]
    public string Token { get; set; } = null!;
}
