namespace Application.Auth;

public record ExternalIdentity(string Subject, string Email, bool EmailVerified, string? FullName);
