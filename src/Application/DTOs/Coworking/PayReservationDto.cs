namespace Application.DTOs.Coworking;

using System.ComponentModel.DataAnnotations;
using Application.Payments;

public class PayReservationDto
{
    [Required]
    [RegularExpression("^(Visa|Mastercard|Amex)$")]
    public string CardBrand { get; set; } = null!;

    [Required]
    [RegularExpression("^[0-9]{4}$")]
    public string CardLast4 { get; set; } = null!;

    public CardInput ToCard() => new(CardBrand, CardLast4);
}
