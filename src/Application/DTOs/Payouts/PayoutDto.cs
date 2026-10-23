namespace Application.DTOs.Payouts;

using Application.Payouts;
using Domain.Entities;
using Domain.Enums;

public class PayoutDto
{
    public int Id { get; set; }
    public PayoutKind Kind { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "ARS";
    public string TransferId { get; set; } = null!;
    public string MaskedAccount { get; set; } = null!;
    public string Institution { get; set; } = null!;
    public DateTime CreatedAt { get; set; }

    public static PayoutDto From(Payout payout, PayoutAccount account) => new()
    {
        Id = payout.Id,
        Kind = payout.Kind,
        PeriodStart = payout.PeriodStart,
        PeriodEnd = payout.PeriodEnd,
        Amount = payout.Amount,
        Currency = payout.Currency,
        TransferId = payout.TransferId,
        MaskedAccount = BankAccountRules.Mask(account.AccountNumber),
        Institution = BankAccountRules.InstitutionName(account.AccountNumber),
        CreatedAt = payout.CreatedAt,
    };
}
