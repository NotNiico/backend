namespace Application.Earnings;

using Domain.Enums;

public class EarningsMovement
{
    public int EntryId { get; set; }
    public DateTime OccurredAt { get; set; }
    public LedgerEntryKind Kind { get; set; }
    public int? ReservationId { get; set; }
    public int? SpaceId { get; set; }
    public string? SpaceName { get; set; }
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerEmail { get; set; }
    public string? OperationId { get; set; }
    public string? PayoutAccount { get; set; }
    public decimal Gross { get; set; }
    public decimal Commission { get; set; }
    public decimal Net { get; set; }
}
