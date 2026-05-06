namespace Application.DTOs;

using System.ComponentModel.DataAnnotations;

public class CheckinRequestDto
{
    [Required]
    public string QrToken { get; set; } = null!;
}
