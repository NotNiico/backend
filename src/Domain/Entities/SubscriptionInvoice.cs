namespace Domain.Entities;

using Domain.Enums;

public class SubscriptionInvoice
{
    public int Id { get; set; }
    public int SubscriptionId { get; set; }
    public int OrganizationId { get; set; }
    public string Number { get; set; } = null!;
    public int PlanId { get; set; }
    public InvoiceKind Kind { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "ARS";
    public InvoiceStatus Status { get; set; }
    public string Provider { get; set; } = "Simulated";
    public string? ProviderPaymentId { get; set; }
    public string? StatusDetail { get; set; }
    public string? CardBrand { get; set; }
    public string? CardLast4 { get; set; }
    public int AttemptCount { get; set; }
    public DateTime DueAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public bool PaidOutOfBand { get; set; }
    public int? MarkedPaidByUserId { get; set; }
    public DateTime CreatedAt { get; set; }

    public string? PlanName { get; set; }
    public string? OrganizationName { get; set; }
}
