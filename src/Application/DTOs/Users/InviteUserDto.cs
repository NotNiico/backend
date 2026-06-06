namespace Application.DTOs.Users;

using System.ComponentModel.DataAnnotations;
using Domain.Enums;

public class InviteUserDto
{
    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = null!;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = null!;

    [Required]
    public RoleType Role { get; set; }
}
