namespace Application.Payments;

public static class SimulatedCardRules
{
    public const string ApprovedDetail = "approved";

    public sealed record Decision(bool Approved, string StatusDetail, string? Message);

    private static readonly Decision Approved = new(true, ApprovedDetail, null);

    public static Decision Decide(string last4) => last4 switch
    {
        "0002" => new(false, "card_declined", "La tarjeta fue rechazada. Podés intentar con otra."),
        "9995" => new(false, "insufficient_funds", "La tarjeta no tiene fondos suficientes."),
        "0069" => new(false, "expired_card", "La tarjeta está vencida."),
        "0127" => new(false, "incorrect_cvc", "El código de seguridad es incorrecto."),
        "0119" => new(false, "processing_error", "No se pudo procesar el pago. Intentá nuevamente en unos minutos."),
        _ => Approved,
    };
}
