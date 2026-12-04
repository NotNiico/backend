namespace Domain.Entities;
public class User
{
    public int Id { get; set; }
    public int? OrganizationId { get; set; }
    public int RoleId { get; set; }
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public bool HasPassword => !string.IsNullOrEmpty(PasswordHash);
    public string FullName { get; set; } = null!;
    public string? GoogleSubject { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
    public bool MustChangePassword { get; set; }
    public bool HasPendingInvitation { get; set; }
    public string? PendingEmail { get; set; }

    public Organization? Organization { get; set; }
    public Role Role { get; set; } = null!;
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}