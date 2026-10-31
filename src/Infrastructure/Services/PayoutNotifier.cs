namespace Infrastructure.Services;

using System.Globalization;
using Application.Emails;
using Application.Interfaces;
using Application.Payouts;
using Application.Time;
using Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

public class PayoutNotifier : IPayoutNotifier
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("es-AR");

    private readonly IEmailService _email;
    private readonly IUserRepository _users;
    private readonly IConfiguration _config;
    private readonly ILogger<PayoutNotifier> _logger;

    public PayoutNotifier(IEmailService email, IUserRepository users, IConfiguration config, ILogger<PayoutNotifier> logger)
    {
        _email = email;
        _users = users;
        _config = config;
        _logger = logger;
    }

    public async Task AccountChangedAsync(Organization organization, PayoutAccount account, User changedBy)
    {
        var changedAt = AppTimeZone.ToLocal(account.CreatedAt, AppTimeZone.Resolve(organization.TimeZoneId));
        var details = new PayoutAccountChangeDetails(
            OrganizationName: organization.Name,
            ChangedByName: changedBy.FullName,
            ChangedAtText: changedAt.ToString("d 'de' MMMM 'de' yyyy 'a las' HH:mm", Culture),
            MaskedNumber: BankAccountRules.Mask(account.AccountNumber),
            Institution: BankAccountRules.InstitutionName(account.AccountNumber),
            HolderName: account.HolderName,
            Link: $"{PanelBaseUrl}/mi-organizacion");

        await ForEachAdministratorAsync(organization.Id, "cambio de cuenta para liquidaciones", admin =>
            _email.SendPayoutAccountChangedAsync(admin.Email, admin.FullName, details));
    }

    public async Task PayoutSentAsync(Organization organization, Payout payout, PayoutAccount account, string periodText)
    {
        var details = new PayoutEmailDetails(
            OrganizationName: organization.Name,
            PeriodText: periodText,
            AmountText: $"${payout.Amount.ToString("N0", Culture)}",
            MaskedNumber: BankAccountRules.Mask(account.AccountNumber),
            Institution: BankAccountRules.InstitutionName(account.AccountNumber),
            HolderName: account.HolderName,
            TransferId: payout.TransferId,
            Link: $"{PanelBaseUrl}/ingresos");

        await ForEachAdministratorAsync(organization.Id, "liquidación", admin =>
            _email.SendPayoutSentAsync(admin.Email, admin.FullName, details));
    }

    public async Task AccountMissingAsync(Organization organization, decimal available)
    {
        var amountText = $"${available.ToString("N0", Culture)}";
        var link = $"{PanelBaseUrl}/mi-organizacion";

        await ForEachAdministratorAsync(organization.Id, "cuenta para liquidaciones faltante", admin =>
            _email.SendPayoutAccountMissingAsync(admin.Email, admin.FullName, organization.Name, amountText, link));
    }

    private async Task ForEachAdministratorAsync(int organizationId, string what, Func<User, Task> send)
    {
        IEnumerable<User> admins;
        try
        {
            admins = (await _users.GetAllByOrganizationAsync(organizationId, null, "Administrador", "active", 1, 100)).Items;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo obtener los administradores de la organización {OrganizationId} para el email de {What}.",
                organizationId, what);
            return;
        }

        foreach (var admin in admins)
        {
            try
            {
                await send(admin);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo enviar el email de {What} al administrador {AdminId}.", what, admin.Id);
            }
        }
    }

    private string PanelBaseUrl => _config["Frontend:BaseUrl"] ?? "http://localhost:5173";
}
