namespace Domain.Entities;

using Domain.Enums;

public class LedgerEntry
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public int? PaymentId { get; set; }
    public int? ReservationId { get; set; }
    public int? PayoutId { get; set; }
    public LedgerAccount Account { get; set; }
    public LedgerEntryKind Kind { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "ARS";
    public string? Description { get; set; }
    public DateTime OccurredAt { get; set; }
}
