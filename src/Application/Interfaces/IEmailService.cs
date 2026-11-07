namespace Application.Interfaces;

using Application.Emails;

public interface IEmailService
{
    Task SendWelcomeAdminAsync(string to, string fullName, string temporaryPassword, string? trialEndsText = null);
    Task SendInvitationAsync(string to, string fullName, string organizationName, string activationLink);
    Task SendOrganizationSignupAsync(string to, string fullName, string organizationName, string activationLink, string? trialEndsText);
    Task SendPasswordResetAsync(string to, string fullName, string resetLink);
    Task SendEmailVerificationAsync(string to, string fullName, string verificationLink);
    Task SendEmailChangeConfirmationAsync(string to, string fullName, string confirmationLink);
    Task SendEmailChangeRequestedAsync(string to, string fullName, string newEmail);
    Task SendReservationConfirmedAsync(string to, string fullName, ReservationEmailDetails details, bool approvedByOrganization);
    Task SendPaymentReceivedAwaitingApprovalAsync(string to, string fullName, ReservationEmailDetails details);
    Task SendReservationRejectedAsync(string to, string fullName, ReservationEmailDetails details, string? comments);
    Task SendReservationCancelledAsync(string to, string fullName, ReservationEmailDetails details, bool refunded);
    Task SendReservationCancelledByOrganizationAsync(string to, string fullName, ReservationEmailDetails details);
    Task SendApprovalLapsedAsync(string to, string fullName, ReservationEmailDetails details);
    Task SendNewRequestToAdminAsync(string to, string fullName, ReservationEmailDetails details, string requesterName, string panelLink);
    Task SendPayoutAccountChangedAsync(string to, string fullName, PayoutAccountChangeDetails details);
    Task SendPayoutSentAsync(string to, string fullName, PayoutEmailDetails details);
    Task SendPayoutAccountMissingAsync(string to, string fullName, string organizationName, string amountText, string link);
    Task SendTrialEndingAsync(string to, string fullName, TrialEmailDetails details);
    Task SendTrialEndedAsync(string to, string fullName, TrialEmailDetails details);
    Task SendSubscriptionNoticeAsync(string to, string fullName, SubscriptionNotice notice);
}
