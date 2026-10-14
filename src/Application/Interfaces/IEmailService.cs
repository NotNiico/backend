namespace Application.Interfaces;

public interface IEmailService
{
    Task SendWelcomeAdminAsync(string to, string fullName, string temporaryPassword);
    Task SendInvitationAsync(string to, string fullName, string organizationName, string activationLink);
    Task SendPasswordResetAsync(string to, string fullName, string resetLink);
    Task SendEmailVerificationAsync(string to, string fullName, string verificationLink);
    Task SendEmailChangeConfirmationAsync(string to, string fullName, string confirmationLink);
    Task SendEmailChangeRequestedAsync(string to, string fullName, string newEmail);
}
