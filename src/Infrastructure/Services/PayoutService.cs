namespace Infrastructure.Services;

using System.Collections.Concurrent;
using System.Globalization;
using Application.DTOs.Payouts;
using Application.Earnings;
using Application.Interfaces;
using Application.Payments;
using Application.Payouts;
using Application.Time;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Extensions.Logging;

public class PayoutService : IPayoutService
{
    public const string MissingAccountNotice = "MissingAccount";
    public const string NothingDueNotice = "NothingDue";

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("es-AR");
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> Locks = new();

    private readonly IOrganizationRepository _orgs;
    private readonly IPayoutAccountRepository _accounts;
    private readonly IPayoutRepository _payouts;
    private readonly ILedgerRepository _ledger;
    private readonly IPayoutNotifier _notifier;
    private readonly TimeProvider _clock;
    private readonly ILogger<PayoutService> _logger;

    public PayoutService(
        IOrganizationRepository orgs,
        IPayoutAccountRepository accounts,
        IPayoutRepository payouts,
        ILedgerRepository ledger,
        IPayoutNotifier notifier,
        TimeProvider clock,
        ILogger<PayoutService> logger)
    {
        _orgs = orgs;
        _accounts = accounts;
        _payouts = payouts;
        _ledger = ledger;
        _notifier = notifier;
        _clock = clock;
        _logger = logger;
    }

    public async Task<PayoutDto> PayOutNowAsync(int organizationId, int requestedByUserId)
    {
        var org = await _orgs.GetByIdAsync(organizationId)
            ?? throw new InvalidOperationException("Organización no encontrada.");

        return await WithLockAsync(organizationId, async () =>
        {
            var account = await _accounts.GetActiveAsync(organizationId)
                ?? throw new InvalidOperationException("La organización todavía no cargó la cuenta para liquidaciones.");

            var now = _clock.UtcNow();
            var available = await AvailableAsync(organizationId);
            if (available <= 0)
                throw new InvalidOperationException("La organización no tiene saldo disponible para liquidar.");

            var last = await _payouts.GetLastAsync(organizationId);
            var periodStart = last?.PeriodEnd ?? org.CreatedAt;
            if (periodStart >= now) periodStart = now.AddSeconds(-1);

            var localNow = AppTimeZone.ToLocal(now, AppTimeZone.Resolve(org.TimeZoneId));
            var periodText = $"hasta el {localNow.ToString("d 'de' MMMM 'de' yyyy", Culture)}";

            var payout = await CreateAsync(org, account, PayoutKind.Manual, periodStart, now, available,
                requestedByUserId, $"Liquidación anticipada {periodText}", periodText);

            return PayoutDto.From(payout, account);
        });
    }

    public async Task RunMonthlyAsync()
    {
        var organizations = (await _orgs.GetAllAsync()).Where(o => o.IsActive).ToList();

        foreach (var org in organizations)
        {
            try
            {
                await RunMonthlyForAsync(org);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falló la liquidación mensual de la organización {OrganizationId}.", org.Id);
            }
        }
    }

    public async Task<decimal> AvailableAsync(int organizationId) =>
        EarningsBalance.Compute(await _ledger.GetBalanceRowsAsync(organizationId), _clock.UtcNow()).Available;

    private async Task RunMonthlyForAsync(Organization org)
    {
        var period = PayoutSchedule.LatestDuePeriod(AppTimeZone.Resolve(org.TimeZoneId), _clock.UtcNow());
        if (await IsSettledAsync(org.Id, period.To)) return;

        await WithLockAsync(org.Id, async () =>
        {
            if (await IsSettledAsync(org.Id, period.To)) return 0;

            var available = await AvailableAsync(org.Id);
            if (available <= 0)
            {
                await _payouts.TryRecordNoticeAsync(org.Id, period.To, NothingDueNotice);
                return 0;
            }

            var account = await _accounts.GetActiveAsync(org.Id);
            if (account is null)
            {
                if (await _payouts.TryRecordNoticeAsync(org.Id, period.To, MissingAccountNotice))
                    await _notifier.AccountMissingAsync(org, available);
                return 0;
            }

            var monthText = PayoutSchedule.MonthLabel(period.LocalMonthStart);
            await CreateAsync(org, account, PayoutKind.Monthly, period.From, period.To, available,
                null, $"Liquidación de {monthText}", $"de {monthText}");

            _logger.LogInformation("Liquidación mensual de {Amount} a la organización {OrganizationId}.", available, org.Id);
            return 0;
        });
    }

    private async Task<bool> IsSettledAsync(int organizationId, DateTime periodEnd) =>
        await _payouts.HasMonthlyAsync(organizationId, periodEnd)
        || await _payouts.HasNoticeAsync(organizationId, periodEnd, NothingDueNotice);

    private async Task<Payout> CreateAsync(
        Organization org, PayoutAccount account, PayoutKind kind, DateTime periodStart, DateTime periodEnd,
        decimal amount, int? requestedByUserId, string description, string periodText)
    {
        var now = _clock.UtcNow();
        var payout = new Payout
        {
            OrganizationId = org.Id,
            PayoutAccountId = account.Id,
            Kind = kind,
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            Amount = amount,
            TransferId = OperationId.New(now, OperationId.TransferPrefix),
            CreatedAt = now,
            CreatedByUserId = requestedByUserId,
        };

        await _payouts.CreateWithEntryAsync(payout, description);
        await _notifier.PayoutSentAsync(org, payout, account, periodText);
        return payout;
    }

    private static async Task<T> WithLockAsync<T>(int organizationId, Func<Task<T>> action)
    {
        var gate = Locks.GetOrAdd(organizationId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync();
        try
        {
            return await action();
        }
        finally
        {
            gate.Release();
        }
    }
}
