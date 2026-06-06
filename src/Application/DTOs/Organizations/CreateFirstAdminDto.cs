namespace Application.DTOs.Organizations;

using System.ComponentModel.DataAnnotations;

public class CreateFirstAdminDto
{
    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = null!;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = null!;
}
