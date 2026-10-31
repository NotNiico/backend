namespace Application.Interfaces;

using Application.Payments;

public interface IPaymentGateway
{
    Task<PaymentResult> ChargeAsync(decimal amount, string currency, CardInput card);
    Task<bool> RefundAsync(string? providerPaymentId);
}
