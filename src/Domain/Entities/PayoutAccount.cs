namespace Domain.Entities;

public class PayoutAccount
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public string AccountNumber { get; set; } = null!;
    public string? Alias { get; set; }
    public string HolderName { get; set; } = null!;
    public string HolderTaxId { get; set; } = null!;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public int CreatedByUserId { get; set; }
    public DateTime? DeactivatedAt { get; set; }
}
