namespace Application.Payments;

public sealed record PaymentResult(bool Approved, string? ProviderPaymentId, string StatusDetail, string? Message)
{
    public static PaymentResult Success(string providerPaymentId) =>
        new(true, providerPaymentId, SimulatedCardRules.ApprovedDetail, null);

    public static PaymentResult Failure(string statusDetail, string message) =>
        new(false, null, statusDetail, message);
}
