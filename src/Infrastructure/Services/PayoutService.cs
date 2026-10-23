namespace Infrastructure.Services;

using System.Collections.Concurrent;
using System.Globalization;
using Application.DTOs.Payouts;
using Application.Earnings;
using Application.Interfaces;
using Application.Payments;
using Application.Time;
using Domain.Entities;
using Domain.Enums;

public class PayoutService : IPayoutService
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("es-AR");
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> Locks = new();

    private readonly IOrganizationRepository _orgs;
    private readonly IPayoutAccountRepository _accounts;
    private readonly IPayoutRepository _payouts;
    private readonly ILedgerRepository _ledger;
    private readonly IPayoutNotifier _notifier;
    private readonly TimeProvider _clock;

    public PayoutService(
        IOrganizationRepository orgs,
        IPayoutAccountRepository accounts,
        IPayoutRepository payouts,
        ILedgerRepository ledger,
        IPayoutNotifier notifier,
        TimeProvider clock)
    {
        _orgs = orgs;
        _accounts = accounts;
        _payouts = payouts;
        _ledger = ledger;
        _notifier = notifier;
        _clock = clock;
    }

    public async Task<PayoutDto> PayOutNowAsync(int organizationId, int requestedByUserId)
    {
        var gate = Locks.GetOrAdd(organizationId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync();
        try
        {
            var org = await _orgs.GetByIdAsync(organizationId)
                ?? throw new InvalidOperationException("Organización no encontrada.");

            var account = await _accounts.GetActiveAsync(organizationId)
                ?? throw new InvalidOperationException("La organización todavía no cargó la cuenta para liquidaciones.");

            var now = _clock.UtcNow();
            var available = await AvailableAsync(organizationId, now);
            if (available <= 0)
                throw new InvalidOperationException("La organización no tiene saldo disponible para liquidar.");

            var last = await _payouts.GetLastAsync(organizationId);
            var periodStart = last?.PeriodEnd ?? org.CreatedAt;
            if (periodStart >= now) periodStart = now.AddSeconds(-1);

            var zone = AppTimeZone.Resolve(org.TimeZoneId);
            var localNow = AppTimeZone.ToLocal(now, zone);
            var payout = new Payout
            {
                OrganizationId = organizationId,
                PayoutAccountId = account.Id,
                Kind = PayoutKind.Manual,
                PeriodStart = periodStart,
                PeriodEnd = now,
                Amount = available,
                TransferId = OperationId.New(now, OperationId.TransferPrefix),
                CreatedAt = now,
                CreatedByUserId = requestedByUserId,
            };

            var periodText = $"hasta el {localNow.ToString("d 'de' MMMM 'de' yyyy", Culture)}";
            await _payouts.CreateWithEntryAsync(payout, $"Liquidación anticipada {periodText}");
            await _notifier.PayoutSentAsync(org, payout, account, periodText);

            return PayoutDto.From(payout, account);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<decimal> AvailableAsync(int organizationId, DateTime now) =>
        EarningsBalance.Compute(await _ledger.GetBalanceRowsAsync(organizationId), now).Available;
}
