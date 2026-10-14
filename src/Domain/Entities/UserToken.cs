namespace Domain.Entities;

public class UserToken
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Purpose { get; set; } = null!;
    public string TokenHash { get; set; } = null!;
    public string? NewEmail { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UsedAt { get; set; }
}
