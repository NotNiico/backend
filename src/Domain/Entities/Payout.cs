namespace Domain.Entities;

using Domain.Enums;

public class Payout
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public int PayoutAccountId { get; set; }
    public PayoutKind Kind { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "ARS";
    public string TransferId { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public int? CreatedByUserId { get; set; }
}
