namespace Infrastructure.Services;

using Application.DTOs.Payouts;
using Application.Interfaces;
using Application.Payouts;
using Application.Time;
using Domain.Entities;

public class PayoutAccountService : IPayoutAccountService
{
    private readonly IPayoutAccountRepository _accounts;
    private readonly IOrganizationRepository _orgs;
    private readonly IUserRepository _users;
    private readonly IPayoutNotifier _notifier;
    private readonly ISubscriptionService _subscriptions;
    private readonly TimeProvider _clock;

    public PayoutAccountService(
        IPayoutAccountRepository accounts,
        IOrganizationRepository orgs,
        IUserRepository users,
        IPayoutNotifier notifier,
        ISubscriptionService subscriptions,
        TimeProvider clock)
    {
        _accounts = accounts;
        _orgs = orgs;
        _users = users;
        _notifier = notifier;
        _subscriptions = subscriptions;
        _clock = clock;
    }

    public async Task<PayoutAccountDto?> GetActiveAsync(int organizationId)
    {
        var account = await _accounts.GetActiveAsync(organizationId);
        if (account is null) return null;

        var author = await _users.GetByIdAsync(account.CreatedByUserId);
        return PayoutAccountDto.From(account, author?.FullName);
    }

    public async Task<PayoutAccountDto> ReplaceAsync(int organizationId, int userId, UpdatePayoutAccountDto dto)
    {
        var org = await _orgs.GetByIdAsync(organizationId)
            ?? throw new InvalidOperationException("Organización no encontrada.");

        if (!(await _subscriptions.GetAccessAsync(organizationId)).CoworkingEnabled)
            throw new InvalidOperationException("La cuenta para liquidaciones solo se usa con el coworking habilitado.");

        var user = await _users.GetByIdAsync(userId);
        if (user is null || !user.IsActive || !BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
            throw new InvalidOperationException("La contraseña actual es incorrecta.");

        var account = new PayoutAccount
        {
            OrganizationId = organizationId,
            AccountNumber = BankAccountRules.Digits(dto.AccountNumber),
            Alias = string.IsNullOrWhiteSpace(dto.Alias) ? null : dto.Alias.Trim(),
            HolderName = dto.HolderName.Trim(),
            HolderTaxId = BankAccountRules.Digits(dto.HolderTaxId),
            CreatedByUserId = userId,
        };

        if (BankAccountRules.Validate(account.AccountNumber, account.Alias, account.HolderName, account.HolderTaxId) is string error)
            throw new InvalidOperationException(error);

        var now = _clock.UtcNow();
        account.Id = await _accounts.ReplaceActiveAsync(account, now);
        account.IsActive = true;
        account.CreatedAt = now;

        await _notifier.AccountChangedAsync(org, account, user);

        return PayoutAccountDto.From(account, user.FullName);
    }
}
