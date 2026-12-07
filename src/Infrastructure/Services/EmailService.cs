namespace Infrastructure.Services;

using Application.Emails;
using Application.Interfaces;
using Application.Subscriptions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Mail;

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    private bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_config["Email:SmtpHost"]);

    private async Task SendAsync(string to, string subject, string htmlBody)
    {
        if (!IsConfigured)
        {
            _logger.LogInformation("[EMAIL → {To}]\nSubject: {Subject}\n{Body}", to, subject, htmlBody);
            return;
        }

        using var client = new SmtpClient(_config["Email:SmtpHost"])
        {
            Port = int.Parse(_config["Email:SmtpPort"] ?? "587"),
            EnableSsl = bool.Parse(_config["Email:UseSsl"] ?? "true")
        };

        var apiKey = _config["Email:ApiKey"];
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            client.Credentials = new NetworkCredential(_config["Email:Username"] ?? "apikey", apiKey);
        }

        var message = new MailMessage
        {
            From = new MailAddress(_config["Email:From"]!, _config["Email:FromName"] ?? "Optimeet"),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };
        message.To.Add(to);

        await client.SendMailAsync(message);
    }

    public Task SendWelcomeAdminAsync(string to, string fullName, string temporaryPassword, string? trialEndsText = null) =>
        SendAsync(to, "Tu cuenta Optimeet está lista",
            $"<p>Hola {fullName},</p>" +
            $"<p>Tu cuenta de administrador en Optimeet está lista.</p>" +
            $"<p><strong>Contraseña temporal:</strong> {temporaryPassword}</p>" +
            $"<p>Ingresá al manager web y cambiá tu contraseña al iniciar sesión.</p>" +
            (trialEndsText is null
                ? ""
                : $"<p>Tu organización arranca con una prueba gratuita hasta el {WebUtility.HtmlEncode(trialEndsText)}. " +
                  "En Mi plan podés ver qué incluye y qué plan sigue después.</p>"));

    public Task SendInvitationAsync(string to, string fullName, string organizationName, string activationLink) =>
        SendAsync(to, "Te invitaron a Optimeet",
            $"<p>Hola {fullName},</p>" +
            $"<p>Fuiste invitado a unirte a <strong>{organizationName}</strong> en Optimeet.</p>" +
            $"<p><a href=\"{activationLink}\">Activá tu cuenta</a></p>" +
            $"<p>Este link expira en 72 horas.</p>");

    public Task SendOrganizationSignupAsync(string to, string fullName, string organizationName, string activationLink, string? trialEndsText)
    {
        var paragraphs = new List<string>
        {
            Greeting(fullName),
            EmailTemplates.Paragraph(
                $"Registraste <strong>{EmailTemplates.Encode(organizationName)}</strong> en Optimeet. " +
                "Para entrar al panel, activá tu cuenta y elegí una contraseña."),
        };
        if (trialEndsText is not null)
            paragraphs.Add(EmailTemplates.Paragraph(
                $"La prueba gratuita dura hasta el <strong>{EmailTemplates.Encode(trialEndsText)}</strong>. " +
                "En Mi plan podés ver qué incluye y elegir un plan cuando quieras."));
        paragraphs.Add(EmailTemplates.Paragraph(
            $"El enlace vence en {OrganizationSignup.ActivationHours} horas. Si no registraste esta empresa, podés ignorar este email."));

        return SendAsync(to, "Activá tu cuenta de Optimeet",
            EmailTemplates.Render("Activá tu cuenta", paragraphs, ("Activar mi cuenta", activationLink)));
    }

    public Task SendPasswordResetAsync(string to, string fullName, string resetLink) =>
        SendAsync(to, "Recuperá tu contraseña",
            $"<p>Hola {fullName},</p>" +
            $"<p>Solicitaste restablecer tu contraseña de Optimeet.</p>" +
            $"<p><a href=\"{resetLink}\">Restablecer contraseña</a></p>" +
            $"<p>Este link expira en 1 hora. Si no lo solicitaste, ignorá este email.</p>");

    public Task SendEmailChangeConfirmationAsync(string to, string fullName, string confirmationLink) =>
        SendAsync(to, "Confirmá tu nuevo email",
            $"<p>Hola {WebUtility.HtmlEncode(fullName)},</p>" +
            $"<p>Pediste usar esta dirección para tu cuenta de Optimeet. Para confirmarla, abrí este enlace:</p>" +
            $"<p><a href=\"{confirmationLink}\">Confirmar email</a></p>" +
            $"<p>El enlace vence en 24 horas. Hasta que lo confirmes, seguís ingresando con tu email anterior.</p>" +
            $"<p>Si no lo pediste, podés ignorar este email.</p>");

    public Task SendEmailChangeRequestedAsync(string to, string fullName, string newEmail) =>
        SendAsync(to, "Se pidió cambiar el email de tu cuenta",
            $"<p>Hola {WebUtility.HtmlEncode(fullName)},</p>" +
            $"<p>Se pidió cambiar el email de tu cuenta de Optimeet a <strong>{WebUtility.HtmlEncode(newEmail)}</strong>. " +
            $"El cambio se aplica recién cuando se confirma desde esa casilla.</p>" +
            $"<p>Si no fuiste vos, cambiá tu contraseña desde tu perfil.</p>");

    public Task SendEmailChangeConfirmedAsync(string to, string fullName, string newEmail) =>
        SendAsync(to, "Se cambió el email de tu cuenta",
            $"<p>Hola {WebUtility.HtmlEncode(fullName)},</p>" +
            $"<p>Se confirmó el cambio del email de tu cuenta de Optimeet. Desde ahora ingresás con <strong>{WebUtility.HtmlEncode(newEmail)}</strong> " +
            $"y ya no vas a recibir avisos en esta casilla. Las sesiones que estaban abiertas se cerraron.</p>");

    private const string CancellationNote =
        "Podés cancelar hasta 24 horas antes del inicio con reembolso total. Con menos de 24 horas de anticipación, el pago no se devuelve.";

    private static string Greeting(string fullName) => EmailTemplates.Paragraph($"Hola {EmailTemplates.Encode(fullName)},");

    private static (string Label, string Url) ViewReservation(ReservationEmailDetails d) => ("Ver mi reserva", d.Link);

    public Task SendReservationConfirmedAsync(string to, string fullName, ReservationEmailDetails details, bool approvedByOrganization) =>
        SendAsync(to, "Reserva confirmada", EmailTemplates.Render("Reserva confirmada",
            [
                Greeting(fullName),
                EmailTemplates.Paragraph(approvedByOrganization
                    ? "La empresa aprobó tu solicitud y la reserva quedó confirmada."
                    : "Recibimos tu pago y la reserva quedó confirmada."),
                EmailTemplates.ReservationBlock(details),
                EmailTemplates.Paragraph(CancellationNote),
                EmailTemplates.Paragraph("Si la empresa te pide acreditar la reserva, podés mostrarla desde la web con el botón de abajo."),
            ],
            ViewReservation(details)));

    public Task SendPaymentReceivedAwaitingApprovalAsync(string to, string fullName, ReservationEmailDetails details) =>
        SendAsync(to, "Pago recibido: esperamos la respuesta de la empresa", EmailTemplates.Render("Pago recibido",
            [
                Greeting(fullName),
                EmailTemplates.Paragraph("Recibimos tu pago. Este espacio requiere aprobación de la empresa, así que la reserva queda pendiente hasta que responda."),
                EmailTemplates.ReservationBlock(details),
                EmailTemplates.Paragraph("Te avisamos por email apenas haya una respuesta. Si la empresa no aprueba la solicitud, te devolvemos el total."),
            ],
            ViewReservation(details)));

    public Task SendReservationRejectedAsync(string to, string fullName, ReservationEmailDetails details, string? comments)
    {
        var paragraphs = new List<string>
        {
            Greeting(fullName),
            EmailTemplates.Paragraph("La empresa no aprobó tu solicitud de reserva."),
        };
        if (!string.IsNullOrWhiteSpace(comments))
            paragraphs.Add(EmailTemplates.Paragraph($"Comentario de la empresa: <em>“{EmailTemplates.Encode(comments)}”</em>"));
        paragraphs.Add(EmailTemplates.ReservationBlock(details, "Monto devuelto"));
        paragraphs.Add(EmailTemplates.Paragraph($"Te devolvemos {EmailTemplates.Encode(details.AmountText)}. El reembolso ya quedó registrado."));

        return SendAsync(to, "Reserva rechazada: te devolvemos el pago",
            EmailTemplates.Render("Reserva rechazada", paragraphs, ViewReservation(details)));
    }

    public Task SendReservationCancelledAsync(string to, string fullName, ReservationEmailDetails details, bool refunded) =>
        SendAsync(to, "Reserva cancelada", EmailTemplates.Render("Reserva cancelada",
            [
                Greeting(fullName),
                EmailTemplates.Paragraph("Cancelaste tu reserva y el horario volvió a estar disponible."),
                EmailTemplates.ReservationBlock(details, refunded ? "Monto devuelto" : "Monto"),
                EmailTemplates.Paragraph(refunded
                    ? $"Te devolvemos {EmailTemplates.Encode(details.AmountText)}. El reembolso ya quedó registrado."
                    : "Como cancelaste con menos de 24 horas de anticipación, el pago no se devuelve."),
            ],
            ViewReservation(details)));

    public Task SendReservationCancelledByOrganizationAsync(string to, string fullName, ReservationEmailDetails details) =>
        SendAsync(to, "La empresa canceló tu reserva: te devolvemos el pago", EmailTemplates.Render("La empresa canceló tu reserva",
            [
                Greeting(fullName),
                EmailTemplates.Paragraph($"{EmailTemplates.Encode(details.OrganizationName)} canceló tu reserva. Lamentamos el inconveniente."),
                EmailTemplates.ReservationBlock(details, "Monto devuelto"),
                EmailTemplates.Paragraph($"Te devolvemos {EmailTemplates.Encode(details.AmountText)}, el total de lo que pagaste. El reembolso ya quedó registrado."),
            ],
            ViewReservation(details)));

    public Task SendApprovalLapsedAsync(string to, string fullName, ReservationEmailDetails details) =>
        SendAsync(to, "La empresa no respondió: te devolvemos el pago", EmailTemplates.Render("Solicitud sin respuesta",
            [
                Greeting(fullName),
                EmailTemplates.Paragraph("La empresa no respondió tu solicitud antes del horario de la reserva, así que la reserva venció."),
                EmailTemplates.ReservationBlock(details, "Monto devuelto"),
                EmailTemplates.Paragraph($"Te devolvemos {EmailTemplates.Encode(details.AmountText)}. El reembolso ya quedó registrado."),
            ],
            ViewReservation(details)));

    public Task SendNewRequestToAdminAsync(string to, string fullName, ReservationEmailDetails details, string requesterName, string panelLink) =>
        SendAsync(to, "Nueva solicitud de reserva", EmailTemplates.Render("Nueva solicitud de reserva",
            [
                Greeting(fullName),
                EmailTemplates.Paragraph($"<strong>{EmailTemplates.Encode(requesterName)}</strong> solicitó una reserva coworking y ya pagó. Hace falta aprobarla o rechazarla antes del horario de inicio; si no hay respuesta, la solicitud vence y el pago se devuelve."),
                EmailTemplates.ReservationBlock(details),
            ],
            ("Ver solicitudes", panelLink)));

    public Task SendPayoutAccountChangedAsync(string to, string fullName, PayoutAccountChangeDetails details) =>
        SendAsync(to, "Se cambió la cuenta para liquidaciones", EmailTemplates.Render("Cuenta para liquidaciones actualizada",
            [
                Greeting(fullName),
                EmailTemplates.Paragraph(
                    $"<strong>{EmailTemplates.Encode(details.ChangedByName)}</strong> cambió la cuenta donde " +
                    $"<strong>{EmailTemplates.Encode(details.OrganizationName)}</strong> recibe las liquidaciones de coworking, " +
                    $"el {EmailTemplates.Encode(details.ChangedAtText)}."),
                EmailTemplates.Paragraph(
                    $"Cuenta nueva: <strong>{EmailTemplates.Encode(details.MaskedNumber)}</strong><br>" +
                    $"{EmailTemplates.Encode(details.Institution)}<br>" +
                    $"Titular: {EmailTemplates.Encode(details.HolderName)}"),
                EmailTemplates.Paragraph(
                    "Las próximas liquidaciones se van a transferir a esta cuenta. Si nadie de tu organización hizo este " +
                    "cambio, revisá la cuenta y cambiá tu contraseña cuanto antes."),
            ],
            ("Ver la cuenta", details.Link)));

    public Task SendPayoutSentAsync(string to, string fullName, PayoutEmailDetails details) =>
        SendAsync(to, $"Te transferimos {details.AmountText}", EmailTemplates.Render("Liquidación transferida",
            [
                Greeting(fullName),
                EmailTemplates.Paragraph(
                    $"Transferimos <strong>{EmailTemplates.Encode(details.AmountText)}</strong> a " +
                    $"<strong>{EmailTemplates.Encode(details.OrganizationName)}</strong> por las reservas coworking " +
                    $"{EmailTemplates.Encode(details.PeriodText)}, con la comisión de Optimeet ya descontada."),
                EmailTemplates.Paragraph(
                    $"Cuenta de destino: <strong>{EmailTemplates.Encode(details.MaskedNumber)}</strong><br>" +
                    $"{EmailTemplates.Encode(details.Institution)}<br>" +
                    $"Titular: {EmailTemplates.Encode(details.HolderName)}<br>" +
                    $"Nº de transferencia: {EmailTemplates.Encode(details.TransferId)}"),
                EmailTemplates.Paragraph(
                    "Las reservas que todavía se pueden reembolsar quedan para la próxima liquidación. " +
                    "El detalle de cada cobro está en Ingresos."),
            ],
            ("Ver ingresos", details.Link)));

    public Task SendPayoutAccountMissingAsync(string to, string fullName, string organizationName, string amountText, string link) =>
        SendAsync(to, "Falta la cuenta para liquidaciones", EmailTemplates.Render("Tenés saldo para liquidar",
            [
                Greeting(fullName),
                EmailTemplates.Paragraph(
                    $"<strong>{EmailTemplates.Encode(organizationName)}</strong> tiene " +
                    $"<strong>{EmailTemplates.Encode(amountText)}</strong> disponibles por reservas coworking, " +
                    "pero todavía no cargó la cuenta donde transferirlos."),
                EmailTemplates.Paragraph(
                    "Cargá el CBU o CVU en Mi organización. El saldo queda guardado y se transfiere en la próxima " +
                    "liquidación, el primer día del mes."),
            ],
            ("Cargar la cuenta", link)));

    private static IEnumerable<string> PlanChangeNotes(TrialEmailDetails d, bool alreadyChanged)
    {
        if (d.LostFeaturesText.Length > 0)
            yield return EmailTemplates.Paragraph(alreadyChanged
                ? $"El plan {EmailTemplates.Encode(d.NextPlanName)} no incluye {EmailTemplates.Encode(d.LostFeaturesText)}, así que dejaron de estar disponibles."
                : $"El plan {EmailTemplates.Encode(d.NextPlanName)} no incluye {EmailTemplates.Encode(d.LostFeaturesText)}.");

        if (d.ExceededLimitsText.Length > 0)
            yield return EmailTemplates.Paragraph(
                $"Hoy {(alreadyChanged ? "tenés" : "vas a tener")} más de lo que permite el plan " +
                $"({EmailTemplates.Encode(d.ExceededLimitsText)}). No se borra nada, pero no se pueden sumar más hasta liberar lugar.");
    }

    public Task SendTrialEndingAsync(string to, string fullName, TrialEmailDetails details) =>
        SendAsync(to, $"La prueba de Optimeet termina el {details.DateText}", EmailTemplates.Render("Tu prueba termina pronto",
            [
                Greeting(fullName),
                EmailTemplates.Paragraph(
                    $"La prueba gratuita de <strong>{EmailTemplates.Encode(details.OrganizationName)}</strong> termina el " +
                    $"<strong>{EmailTemplates.Encode(details.DateText)}</strong>. Ese día la organización pasa al plan " +
                    $"<strong>{EmailTemplates.Encode(details.NextPlanName)}</strong> ({EmailTemplates.Encode(details.NextPlanPriceText)})."),
                .. PlanChangeNotes(details, alreadyChanged: false),
                EmailTemplates.Paragraph("Si preferís otro plan, podés elegirlo desde Mi plan antes de esa fecha."),
            ],
            ("Ver mi plan", details.Link)));

    public Task SendTrialEndedAsync(string to, string fullName, TrialEmailDetails details) =>
        SendAsync(to, $"Terminó la prueba de Optimeet: pasaste al plan {details.NextPlanName}", EmailTemplates.Render("Terminó la prueba",
            [
                Greeting(fullName),
                EmailTemplates.Paragraph(
                    $"La prueba gratuita de <strong>{EmailTemplates.Encode(details.OrganizationName)}</strong> terminó y la " +
                    $"organización pasó al plan <strong>{EmailTemplates.Encode(details.NextPlanName)}</strong> " +
                    $"({EmailTemplates.Encode(details.NextPlanPriceText)})."),
                .. PlanChangeNotes(details, alreadyChanged: true),
                EmailTemplates.Paragraph(
                    $"La primera factura vence hoy. Hay tiempo hasta el <strong>{EmailTemplates.Encode(details.DateText)}</strong> " +
                    "para pagarla desde Mi plan; después, la cuenta queda suspendida hasta regularizarla. También podés elegir otro plan."),
            ],
            ("Pagar desde Mi plan", details.Link)));

    public Task SendSubscriptionNoticeAsync(string to, string fullName, SubscriptionNotice notice) =>
        SendAsync(to, notice.Subject, EmailTemplates.Render(notice.Title,
            [
                Greeting(fullName),
                .. notice.Paragraphs.Select(p => EmailTemplates.Paragraph(EmailTemplates.Encode(p))),
            ],
            (notice.ButtonLabel, notice.Link)));
}
