namespace Infrastructure.Services;

using Application.Interfaces;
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

    public Task SendWelcomeAdminAsync(string to, string fullName, string temporaryPassword) =>
        SendAsync(to, "Tu cuenta Optimeet está lista",
            $"<p>Hola {fullName},</p>" +
            $"<p>Tu cuenta de administrador en Optimeet está lista.</p>" +
            $"<p><strong>Contraseña temporal:</strong> {temporaryPassword}</p>" +
            $"<p>Ingresá al manager web y cambiá tu contraseña al iniciar sesión.</p>");

    public Task SendInvitationAsync(string to, string fullName, string organizationName, string activationLink) =>
        SendAsync(to, "Te invitaron a Optimeet",
            $"<p>Hola {fullName},</p>" +
            $"<p>Fuiste invitado a unirte a <strong>{organizationName}</strong> en Optimeet.</p>" +
            $"<p><a href=\"{activationLink}\">Activá tu cuenta</a></p>" +
            $"<p>Este link expira en 72 horas.</p>");

    public Task SendPasswordResetAsync(string to, string fullName, string resetLink) =>
        SendAsync(to, "Recuperá tu contraseña",
            $"<p>Hola {fullName},</p>" +
            $"<p>Solicitaste restablecer tu contraseña de Optimeet.</p>" +
            $"<p><a href=\"{resetLink}\">Restablecer contraseña</a></p>" +
            $"<p>Este link expira en 1 hora. Si no lo solicitaste, ignorá este email.</p>");

    public Task SendEmailVerificationAsync(string to, string fullName, string verificationLink) =>
        SendAsync(to, "Verificá tu cuenta",
            $"<p>Hola {fullName},</p>" +
            $"<p>Verificá tu dirección de email haciendo click en el siguiente link:</p>" +
            $"<p><a href=\"{verificationLink}\">Verificar email</a></p>" +
            $"<p>Este link expira en 24 horas.</p>");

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
}
