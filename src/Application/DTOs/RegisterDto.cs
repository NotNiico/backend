// RegisterDto.cs
namespace Application.DTOs;

public class RegisterDto
{
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
    public int OrganizationId { get; set; }
    public int RoleId { get; set; }
}