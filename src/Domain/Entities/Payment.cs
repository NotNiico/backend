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
    public string? MpPreferenceId { get; set; }
    public string? MpPaymentId { get; set; }
    public string? MpStatusDetail { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? RefundedAt { get; set; }
}
