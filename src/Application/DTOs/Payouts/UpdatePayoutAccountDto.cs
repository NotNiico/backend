namespace Application.DTOs.Payouts;

using System.ComponentModel.DataAnnotations;

public class UpdatePayoutAccountDto
{
    [Required]
    [MaxLength(40)]
    public string AccountNumber { get; set; } = null!;

    [MaxLength(20)]
    public string? Alias { get; set; }

    [Required]
    [MaxLength(100)]
    public string HolderName { get; set; } = null!;

    [Required]
    [MaxLength(20)]
    public string HolderTaxId { get; set; } = null!;

    [Required]
    public string CurrentPassword { get; set; } = null!;
}
