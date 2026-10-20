namespace Domain.Entities;

using Domain.Enums;

public class Payment
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public int ReservationId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "ARS";
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public string Provider { get; set; } = "Simulated";
    public string? ProviderPaymentId { get; set; }
    public string? StatusDetail { get; set; }
    public string? CardBrand { get; set; }
    public string? CardLast4 { get; set; }
    public DateTime? PaidAt { get; set; }
    public int AttemptCount { get; set; }
    public decimal? CommissionPercent { get; set; }
    public decimal? CommissionAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? RefundedAt { get; set; }
}
