namespace Infrastructure.Payments;

using Application.Interfaces;
using Application.Payments;
using Application.Time;
using Microsoft.Extensions.Configuration;

public class SimulatedPaymentGateway : IPaymentGateway
{
    public const int DefaultLatencyMs = 1500;

    private readonly TimeSpan _latency;
    private readonly TimeProvider _clock;

    public SimulatedPaymentGateway(IConfiguration config, TimeProvider clock)
    {
        _clock = clock;
        _latency = TimeSpan.FromMilliseconds(
            int.TryParse(config["Payments:SimulatedLatencyMs"], out var ms) && ms >= 0 ? ms : DefaultLatencyMs);
    }

    public async Task<PaymentResult> ChargeAsync(decimal amount, string currency, CardInput card)
    {
        if (_latency > TimeSpan.Zero)
            await Task.Delay(_latency, _clock);

        var decision = SimulatedCardRules.Decide(card.Last4);

        return decision.Approved
            ? PaymentResult.Success(OperationId.New(_clock.UtcNow()))
            : PaymentResult.Failure(decision.StatusDetail, decision.Message!);
    }

    public Task<bool> RefundAsync(string? providerPaymentId) => Task.FromResult(true);

    public Task<SavedCard> SaveCardAsync(CardInput card) =>
        Task.FromResult(new SavedCard(
            SimulatedCardRules.TokenFor(card.Last4, Guid.NewGuid().ToString("N")[..12]),
            card.Brand,
            card.Last4));

    public Task<PaymentResult> ChargeSavedCardAsync(decimal amount, string currency, string cardToken)
    {
        var last4 = SimulatedCardRules.Last4FromToken(cardToken)
            ?? throw new InvalidOperationException("La tarjeta registrada no es válida.");
        return ChargeAsync(amount, currency, new CardInput("", last4));
    }
}
