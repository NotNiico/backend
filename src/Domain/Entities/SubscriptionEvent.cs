namespace Domain.Entities;

using Domain.Enums;

public class SubscriptionEvent
{
    public int Id { get; set; }
    public int SubscriptionId { get; set; }
    public SubscriptionEventKind Kind { get; set; }
    public int? FromPlanId { get; set; }
    public int? ToPlanId { get; set; }
    public string? Note { get; set; }
    public int? CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }

    public string? FromPlanName { get; set; }
    public string? ToPlanName { get; set; }
    public string? CreatedByName { get; set; }
}
