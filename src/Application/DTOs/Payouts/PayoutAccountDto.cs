namespace Application.DTOs.Payouts;

using Application.Payouts;
using Domain.Entities;

public class PayoutAccountDto
{
    public string MaskedNumber { get; set; } = null!;
    public bool IsVirtualWallet { get; set; }
    public string Institution { get; set; } = null!;
    public string? Alias { get; set; }
    public string HolderName { get; set; } = null!;
    public string HolderTaxId { get; set; } = null!;
    public DateTime UpdatedAt { get; set; }
    public string? UpdatedByName { get; set; }

    public static PayoutAccountDto From(PayoutAccount account, string? updatedByName) => new()
    {
        MaskedNumber = BankAccountRules.Mask(account.AccountNumber),
        IsVirtualWallet = BankAccountRules.IsVirtualWallet(account.AccountNumber),
        Institution = BankAccountRules.InstitutionName(account.AccountNumber),
        Alias = account.Alias,
        HolderName = account.HolderName,
        HolderTaxId = account.HolderTaxId,
        UpdatedAt = account.CreatedAt,
        UpdatedByName = updatedByName,
    };
}

public class PayoutAccountResponse
{
    public PayoutAccountDto? Account { get; set; }
}
