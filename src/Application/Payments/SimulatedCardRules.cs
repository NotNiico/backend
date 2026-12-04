namespace Application.Payments;

public static class SimulatedCardRules
{
    public const string ApprovedDetail = "approved";
    public const string TokenPrefix = "sim";

    public static string TokenFor(string last4, string randomPart) => $"{TokenPrefix}_{last4}_{randomPart}";

    public static string? Last4FromToken(string token)
    {
        var parts = token.Split('_');
        return parts.Length == 3 && parts[0] == TokenPrefix && parts[1].Length == 4 ? parts[1] : null;
    }

    public sealed record Decision(bool Approved, string StatusDetail, string? Message);

    private static readonly Decision Approved = new(true, ApprovedDetail, null);

    private static readonly string[] TestEndings = ["0002", "9995", "0069", "0127", "0119"];

    public static string? MessageFor(string statusDetail) =>
        TestEndings.Select(Decide).FirstOrDefault(d => d.StatusDetail == statusDetail)?.Message;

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
