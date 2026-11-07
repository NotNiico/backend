namespace Domain.Entities;

using Domain.Enums;

public class Subscription
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public int PlanId { get; set; }
    public SubscriptionStatus Status { get; set; }
    public DateTime CurrentPeriodStart { get; set; }
    public DateTime CurrentPeriodEnd { get; set; }
    public DateTime? TrialEndsAt { get; set; }
    public int? PendingPlanId { get; set; }
    public bool CancelAtPeriodEnd { get; set; }
    public bool IsComplimentary { get; set; }
    public decimal? CustomMonthlyPrice { get; set; }
    public DateTime? SuspendedAt { get; set; }
    public SuspensionReason? SuspensionReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? CardBrand { get; set; }
    public string? CardLast4 { get; set; }
    public string? CardToken { get; set; }

    public Plan Plan { get; set; } = null!;
    public Plan? PendingPlan { get; set; }
}
