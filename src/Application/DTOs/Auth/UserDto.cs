namespace Application.DTOs.Auth;

using Application.DTOs.Subscriptions;

public class UserDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? PendingEmail { get; set; }
    public string Role { get; set; } = null!;
    public int? OrganizationId { get; set; }
    public string? OrganizationName { get; set; }
    public bool OrganizationCoworkingEnabled { get; set; }
    public bool OrganizationReportsEnabled { get; set; }
    public SubscriptionStatusDto? Subscription { get; set; }
    public bool IsActive { get; set; }
    public bool MustChangePassword { get; set; }
    public bool HasPassword { get; set; }
    public bool InvitationPending { get; set; }
    public DateTime CreatedAt { get; set; }
}