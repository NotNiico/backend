namespace Application.DTOs;

using System.ComponentModel.DataAnnotations;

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
}
