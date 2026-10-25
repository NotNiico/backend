namespace Infrastructure.Services;

using System.Globalization;
using Application.Emails;
using Application.Interfaces;
using Application.Time;
using Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

public class ReservationNotifier : IReservationNotifier
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("es-AR");

    private readonly IEmailService _email;
    private readonly IOrganizationRepository _orgs;
    private readonly IUserRepository _users;
    private readonly IConfiguration _config;
    private readonly ILogger<ReservationNotifier> _logger;

    public ReservationNotifier(
        IEmailService email,
        IOrganizationRepository orgs,
        IUserRepository users,
        IConfiguration config,
        ILogger<ReservationNotifier> logger)
    {
        _email = email;
        _orgs = orgs;
        _users = users;
        _config = config;
        _logger = logger;
    }

    public Task PaymentApprovedAsync(Reservation reservation, Payment payment) =>
        SendSafelyAsync("pago aprobado", reservation, async () =>
        {
            var org = await _orgs.GetByIdAsync(reservation.OrganizationId);
            var details = Details(reservation, payment, org);

            if (reservation.Status == "Pending")
            {
                await _email.SendPaymentReceivedAwaitingApprovalAsync(reservation.User.Email, reservation.User.FullName, details);
                await NotifyAdminsAsync(reservation, details);
                return;
            }

            await _email.SendReservationConfirmedAsync(reservation.User.Email, reservation.User.FullName, details, approvedByOrganization: false);
        });

    public Task ApprovedAsync(Reservation reservation, Payment payment) =>
        SendSafelyAsync("solicitud aprobada", reservation, async () =>
        {
            var details = await DetailsAsync(reservation, payment);
            await _email.SendReservationConfirmedAsync(reservation.User.Email, reservation.User.FullName, details, approvedByOrganization: true);
        });

    public Task RejectedAsync(Reservation reservation, Payment payment, string? comments) =>
        SendSafelyAsync("solicitud rechazada", reservation, async () =>
        {
            var details = await DetailsAsync(reservation, payment);
            await _email.SendReservationRejectedAsync(reservation.User.Email, reservation.User.FullName, details, comments);
        });

    public Task CancelledAsync(Reservation reservation, Payment payment, bool refunded) =>
        SendSafelyAsync("reserva cancelada", reservation, async () =>
        {
            var details = await DetailsAsync(reservation, payment);
            await _email.SendReservationCancelledAsync(reservation.User.Email, reservation.User.FullName, details, refunded);
        });

    public Task CancelledByOrganizationAsync(Reservation reservation, Payment payment) =>
        SendSafelyAsync("reserva cancelada por la empresa", reservation, async () =>
        {
            var details = await DetailsAsync(reservation, payment);
            await _email.SendReservationCancelledByOrganizationAsync(reservation.User.Email, reservation.User.FullName, details);
        });

    public Task LapsedAsync(Reservation reservation, Payment payment) =>
        SendSafelyAsync("solicitud vencida", reservation, async () =>
        {
            var details = await DetailsAsync(reservation, payment);
            await _email.SendApprovalLapsedAsync(reservation.User.Email, reservation.User.FullName, details);
        });

    private async Task NotifyAdminsAsync(Reservation reservation, ReservationEmailDetails details)
    {
        var admins = await _users.GetAllByOrganizationAsync(reservation.OrganizationId, null, "Administrador", "active", 1, 100);
        var panelLink = $"{PanelBaseUrl}/solicitudes";

        foreach (var admin in admins.Items)
        {
            try
            {
                await _email.SendNewRequestToAdminAsync(admin.Email, admin.FullName, details, reservation.User.FullName, panelLink);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo avisar al administrador {AdminId} de la solicitud {ReservationId}.", admin.Id, reservation.Id);
            }
        }
    }

    private async Task SendSafelyAsync(string what, Reservation reservation, Func<Task> send)
    {
        try
        {
            await send();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo enviar el email de {What} de la reserva {ReservationId}.", what, reservation.Id);
        }
    }

    private async Task<ReservationEmailDetails> DetailsAsync(Reservation reservation, Payment payment) =>
        Details(reservation, payment, await _orgs.GetByIdAsync(reservation.OrganizationId));

    private ReservationEmailDetails Details(Reservation reservation, Payment payment, Organization? org)
    {
        var zone = AppTimeZone.Resolve(org?.TimeZoneId);
        var start = AppTimeZone.ToLocal(reservation.StartTime, zone);
        var end = AppTimeZone.ToLocal(reservation.EndTime, zone);

        return new ReservationEmailDetails(
            SpaceName: reservation.TargetName ?? "Espacio",
            OrganizationName: org?.Name ?? string.Empty,
            Address: FormatAddress(org),
            DayText: Capitalize(start.ToString("dddd d 'de' MMMM 'de' yyyy", Culture)),
            TimeText: $"{start:HH:mm} a {end:HH:mm}",
            AmountText: FormatAmount(payment.Amount),
            OperationId: payment.ProviderPaymentId,
            Link: $"{CoworkingBaseUrl}/reservas/{reservation.Id}");
    }

    private string CoworkingBaseUrl => _config["Frontend:CoworkingBaseUrl"] ?? "http://localhost:5174";

    private string PanelBaseUrl => _config["Frontend:BaseUrl"] ?? "http://localhost:5173";

    private static string FormatAmount(decimal amount) => $"${amount.ToString("N0", Culture)}";

    private static string? FormatAddress(Organization? org)
    {
        if (org is null) return null;
        var parts = new[] { org.Address, org.Neighborhood, org.City }
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .ToList();
        return parts.Count == 0 ? null : string.Join(", ", parts);
    }

    private static string Capitalize(string text) =>
        text.Length == 0 ? text : char.ToUpper(text[0], Culture) + text[1..];
}
