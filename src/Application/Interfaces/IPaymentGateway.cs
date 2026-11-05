namespace Application.Interfaces;

using Application.Payments;

public interface IPaymentGateway
{
    Task<PaymentResult> ChargeAsync(decimal amount, string currency, CardInput card);
    Task<bool> RefundAsync(string? providerPaymentId);
    Task<SavedCard> SaveCardAsync(CardInput card);
    Task<PaymentResult> ChargeSavedCardAsync(decimal amount, string currency, string cardToken);
}
