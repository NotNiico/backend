namespace Infrastructure.Auth;

using Application.DTOs;
using Application.Auth;
using Application.DTOs.Auth;
using Application.DTOs.Organizations;
using Application.Exceptions;
using Application.Interfaces;
using Application.Security;
using Application.Subscriptions;
using Application.Time;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Extensions.Configuration;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepo;
    private readonly IOrganizationRepository _orgRepo;
    private readonly IJwtService _jwtService;
    private readonly IRefreshTokenRepository _refreshTokenRepo;
    private readonly IUserTokenRepository _userTokenRepo;
    private readonly IEmailService _emailService;
    private readonly ISubscriptionService _subscriptions;
    private readonly IExternalIdentityValidator _externalIdentities;
    private readonly IConfiguration _config;
    private readonly TimeProvider _clock;

    public AuthService(
        IUserRepository userRepo,
        IOrganizationRepository orgRepo,
        IJwtService jwtService,
        IRefreshTokenRepository refreshTokenRepo,
        IUserTokenRepository userTokenRepo,
        IEmailService emailService,
        ISubscriptionService subscriptions,
        IExternalIdentityValidator externalIdentities,
        IConfiguration config,
        TimeProvider clock)
    {
        _userRepo = userRepo;
        _orgRepo = orgRepo;
        _jwtService = jwtService;
        _refreshTokenRepo = refreshTokenRepo;
        _userTokenRepo = userTokenRepo;
        _emailService = emailService;
        _subscriptions = subscriptions;
        _externalIdentities = externalIdentities;
        _config = config;
        _clock = clock;
    }

    private static readonly Dictionary<string, string[]> ClientRoles = new()
    {
        ["panel"] = ["Administrador", "SuperAdmin"],
        ["mobile"] = ["Administrador", "Empleado"],
        ["coworking"] = ["EmpleadoExterno"],
    };

    private static readonly string TimingHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString());

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var user = await _userRepo.GetByEmailAsync(dto.Email);
        var hasPassword = user is { HasPassword: true };
        var passwordMatches = BCrypt.Net.BCrypt.Verify(dto.Password, hasPassword ? user!.PasswordHash : TimingHash) && hasPassword;

        if (user == null || !user.IsActive || !passwordMatches)
            throw new Exception("Credenciales inválidas.");

        if (dto.Client is not null && ClientRoles.TryGetValue(dto.Client, out var allowed) && !allowed.Contains(user.Role.Name))
            throw new Exception(dto.Client == "coworking" ? ExternalSignIn.NotACustomer : "Credenciales inválidas.");

        return await BuildResponseAsync(user);
    }

    public async Task<AuthResponseDto> ExternalLoginAsync(ExternalLoginDto dto)
    {
        if (!ExternalSignIn.TryParseProvider(dto.Provider, out var provider))
            throw new InvalidOperationException(ExternalSignIn.NotConfigured);

        var identity = await _externalIdentities.ValidateAsync(provider, dto.IdToken)
            ?? throw new InvalidOperationException(ExternalSignIn.InvalidToken);

        var linkedUser = await _userRepo.GetByGoogleSubjectAsync(identity.Subject);
        var userByEmail = linkedUser == null ? await _userRepo.GetByEmailAsync(identity.Email) : null;

        switch (ExternalSignIn.Resolve(identity, linkedUser, userByEmail))
        {
            case ExternalSignInAction.SignIn:
                return await BuildResponseAsync(linkedUser!);

            case ExternalSignInAction.Link:
                await _userRepo.LinkGoogleAsync(userByEmail!.Id, identity.Subject);
                return await BuildResponseAsync(userByEmail);

            default:
                var userId = await _userRepo.CreateAsync(new User
                {
                    OrganizationId = null,
                    RoleId = (int)RoleType.EmpleadoExterno,
                    Email = identity.Email,
                    FullName = ExternalSignIn.DisplayName(identity),
                    GoogleSubject = identity.Subject,
                    PasswordHash = string.Empty,
                    IsActive = true,
                    MustChangePassword = false
                });
                var created = await _userRepo.GetByIdAsync(userId);
                return await BuildResponseAsync(created!);
        }
    }

    public async Task<AuthResponseDto> RefreshAsync(string refreshToken)
    {
        var tokenHash = OneTimeToken.Hash(refreshToken);
        var stored = await _refreshTokenRepo.GetByHashAsync(tokenHash);

        if (stored == null || stored.IsRevoked || stored.ExpiresAt < _clock.UtcNow())
            throw new Exception("Refresh token inválido o expirado.");

        var user = await _userRepo.GetByIdAsync(stored.UserId);
        if (user == null || !user.IsActive)
            throw new Exception("Usuario no encontrado o inactivo.");

        await _refreshTokenRepo.RevokeAsync(tokenHash);

        return await BuildResponseAsync(user);
    }

    public async Task LogoutAsync(string refreshToken)
    {
        await _refreshTokenRepo.RevokeAsync(OneTimeToken.Hash(refreshToken));
    }

    public async Task<UserDto?> GetCurrentUserAsync(int userId)
    {
        var user = await _userRepo.GetByIdAsync(userId);
        if (user == null) return null;

        var organization = user.OrganizationId is int orgId
            ? await _orgRepo.GetByIdAsync(orgId)
            : null;
        var access = organization != null ? await _subscriptions.GetAccessAsync(organization.Id) : null;
        var subscription = organization != null ? await _subscriptions.GetStatusAsync(organization.Id) : null;

        return new UserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            PendingEmail = user.PendingEmail,
            Role = user.Role.Name,
            OrganizationId = user.OrganizationId,
            OrganizationName = organization?.Name,
            OrganizationCoworkingEnabled = access?.CoworkingEnabled ?? false,
            OrganizationReportsEnabled = access?.ReportsEnabled ?? false,
            Subscription = subscription,
            IsActive = user.IsActive,
            MustChangePassword = user.MustChangePassword,
            HasPassword = user.HasPassword,
            InvitationPending = !user.IsActive && user.HasPendingInvitation,
            CreatedAt = user.CreatedAt
        };
    }

    public async Task<AuthResponseDto> RegisterExternalAsync(RegisterExternalDto dto)
    {
        var existing = await _userRepo.GetByEmailAsync(dto.Email);
        if (existing != null)
            throw new Exception("Ya existe un usuario con ese email.");

        var user = new User
        {
            OrganizationId = null,
            RoleId = (int)Domain.Enums.RoleType.EmpleadoExterno,
            Email = dto.Email,
            FullName = dto.FullName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            IsActive = true,
            MustChangePassword = false
        };

        var userId = await _userRepo.CreateAsync(user);
        var created = await _userRepo.GetByIdAsync(userId);
        return await BuildResponseAsync(created!);
    }

    public async Task RegisterOrganizationAsync(RegisterOrganizationDto dto)
    {
        var email = dto.Email.Trim();
        var existing = await _userRepo.GetByEmailAsync(email);
        if (existing != null)
        {
            if (OrganizationSignup.CanResendActivation(existing))
                await SendSignupActivationAsync(existing.Id, existing.Email, existing.FullName, existing.OrganizationId!.Value);
            return;
        }

        var organization = new CreateOrganizationDto
        {
            Name = dto.OrganizationName.Trim(),
            Type = OrganizationSignup.OrganizationType
        };
        var organizationId = await _subscriptions.CreateOrganizationAsync(organization, null, null, OrganizationSignup.EventNote, enablePlanCheckin: true);

        var fullName = dto.FullName.Trim();
        var userId = await _userRepo.CreateAsync(new User
        {
            OrganizationId = organizationId,
            RoleId = (int)RoleType.Administrador,
            Email = email,
            FullName = fullName,
            PasswordHash = string.Empty,
            IsActive = false,
            MustChangePassword = false
        });

        await SendSignupActivationAsync(userId, email, fullName, organizationId);
    }

    private async Task SendSignupActivationAsync(int userId, string email, string fullName, int organizationId)
    {
        var organization = await _orgRepo.GetByIdAsync(organizationId);
        if (organization is not { IsActive: true }) return;

        var (token, hash) = OneTimeToken.New();
        await _userTokenRepo.IssueAsync(userId, UserTokenPurpose.Invitation, hash,
            _clock.UtcNow().AddHours(OrganizationSignup.ActivationHours));

        var subscription = await _subscriptions.GetAsync(organizationId);
        var trialEndsText = subscription is { Status: SubscriptionStatus.Trial, TrialEndsAt: DateTime trialEndsAt }
            ? SubscriptionSchedule.DateText(trialEndsAt, organization.TimeZoneId)
            : null;

        var activationLink = $"{_config["Frontend:BaseUrl"] ?? "http://localhost:5173"}/activate?token={Uri.EscapeDataString(token)}";
        await _emailService.SendOrganizationSignupAsync(email, fullName, organization.Name, activationLink, trialEndsText);
    }

    public async Task<AuthResponseDto> ActivateAccountAsync(ActivateAccountDto dto)
    {
        var token = await _userTokenRepo.GetUnusedAsync(OneTimeToken.Hash(dto.Token), UserTokenPurpose.Invitation);

        if (token == null)
            throw new Exception("Token de activación inválido.");

        if (token.ExpiresAt < _clock.UtcNow())
            throw new Exception("El enlace de activación venció. Si te invitaron, pedile un reenvío al administrador; si registraste tu empresa, volvé a registrarla con el mismo email y te llega uno nuevo.");

        await _userRepo.ActivateAsync(token.UserId, BCrypt.Net.BCrypt.HashPassword(dto.NewPassword));
        await _userTokenRepo.MarkUsedAsync(token.Id, _clock.UtcNow());

        var activated = await _userRepo.GetByIdAsync(token.UserId);
        return await BuildResponseAsync(activated!);
    }

    public async Task ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        var user = await _userRepo.GetByEmailAsync(dto.Email);

        // Respondemos igual exista o no el usuario para no revelar información
        if (user == null || !user.IsActive)
            return;

        var (token, hash) = OneTimeToken.New();
        await _userTokenRepo.IssueAsync(user.Id, UserTokenPurpose.PasswordReset, hash, _clock.UtcNow().AddHours(1));

        var resetLink = $"{FrontendBaseUrl(user)}/reset-password?token={Uri.EscapeDataString(token)}";
        await _emailService.SendPasswordResetAsync(user.Email, user.FullName, resetLink);
    }

    public async Task RequestEmailChangeAsync(int userId, string newEmail, string? currentPassword)
    {
        var user = await _userRepo.GetByIdAsync(userId);

        if (user == null || !user.IsActive)
            throw new Exception("Usuario no encontrado o inactivo.");

        if (string.IsNullOrEmpty(currentPassword))
            throw new Exception("Para cambiar el email, ingresá tu contraseña actual.");

        if (!user.HasPassword || !BCrypt.Net.BCrypt.Verify(currentPassword, user.PasswordHash))
            throw new Exception("La contraseña actual es incorrecta.");

        var existing = await _userRepo.GetByEmailAsync(newEmail);
        if (existing != null && existing.Id != userId)
            throw new EmailInUseException();

        var (token, hash) = OneTimeToken.New();
        await _userTokenRepo.IssueAsync(user.Id, UserTokenPurpose.EmailChange, hash, _clock.UtcNow().AddHours(24), newEmail);

        var confirmationLink = $"{FrontendBaseUrl(user)}/confirm-email?token={Uri.EscapeDataString(token)}";
        await _emailService.SendEmailChangeConfirmationAsync(newEmail, user.FullName, confirmationLink);
        await _emailService.SendEmailChangeRequestedAsync(user.Email, user.FullName, newEmail);
    }

    public async Task<string> ConfirmEmailChangeAsync(ConfirmEmailDto dto)
    {
        var token = await _userTokenRepo.GetUnusedAsync(OneTimeToken.Hash(dto.Token), UserTokenPurpose.EmailChange);

        if (token?.NewEmail == null)
            throw new Exception("El enlace de confirmación no es válido o ya se usó.");

        if (token.ExpiresAt < _clock.UtcNow())
            throw new Exception("El enlace de confirmación venció. Pedí el cambio de nuevo desde tu perfil.");

        var user = await _userRepo.GetByIdAsync(token.UserId);
        if (user == null || !user.IsActive)
            throw new Exception("El enlace de confirmación no es válido o ya se usó.");

        var existing = await _userRepo.GetByEmailAsync(token.NewEmail);
        if (existing != null && existing.Id != user.Id)
        {
            await _userTokenRepo.MarkUsedAsync(token.Id, _clock.UtcNow());
            throw new EmailInUseException();
        }

        var previousEmail = user.Email;
        user.Email = token.NewEmail;
        await _userRepo.UpdateAsync(user);
        await _userTokenRepo.MarkUsedAsync(token.Id, _clock.UtcNow());
        await _refreshTokenRepo.RevokeAllByUserAsync(user.Id);
        await _emailService.SendEmailChangeConfirmedAsync(previousEmail, user.FullName, token.NewEmail);
        return token.NewEmail;
    }

    public Task CancelEmailChangeAsync(int userId) =>
        _userTokenRepo.DeleteByUserAsync(userId, UserTokenPurpose.EmailChange);

    private string FrontendBaseUrl(User user) =>
        user.RoleId == (int)RoleType.EmpleadoExterno
            ? _config["Frontend:CoworkingBaseUrl"] ?? "http://localhost:5174"
            : _config["Frontend:BaseUrl"] ?? "http://localhost:5173";

    public async Task ResetPasswordAsync(ResetPasswordDto dto)
    {
        var token = await _userTokenRepo.GetUnusedAsync(OneTimeToken.Hash(dto.Token), UserTokenPurpose.PasswordReset);

        if (token == null)
            throw new Exception("Token de restablecimiento inválido.");

        if (token.ExpiresAt < _clock.UtcNow())
            throw new Exception("El token de restablecimiento expiró.");

        await _userRepo.UpdatePasswordAsync(token.UserId, BCrypt.Net.BCrypt.HashPassword(dto.NewPassword));
        await _userTokenRepo.MarkUsedAsync(token.Id, _clock.UtcNow());
        await _refreshTokenRepo.RevokeAllByUserAsync(token.UserId);
    }

    public async Task<AuthResponseDto> ChangePasswordAsync(int userId, ChangePasswordDto dto)
    {
        var user = await _userRepo.GetByIdAsync(userId);

        if (user == null || !user.IsActive)
            throw new Exception("Usuario no encontrado o inactivo.");

        if (!user.HasPassword || !BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
            throw new Exception("La contraseña actual es incorrecta.");

        await _userRepo.UpdatePasswordAsync(user.Id, BCrypt.Net.BCrypt.HashPassword(dto.NewPassword));
        await _refreshTokenRepo.RevokeAllByUserAsync(user.Id);

        var updated = await _userRepo.GetByIdAsync(user.Id);
        return await BuildResponseAsync(updated!);
    }

    private async Task<AuthResponseDto> BuildResponseAsync(User user)
    {
        var expiryDays = int.Parse(_config["Jwt:RefreshTokenExpiryDays"] ?? "7");
        var rawToken = _jwtService.GenerateRefreshToken();

        await _refreshTokenRepo.CreateAsync(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = OneTimeToken.Hash(rawToken),
            ExpiresAt = _clock.UtcNow().AddDays(expiryDays)
        });

        return new AuthResponseDto
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role.Name,
            Token = _jwtService.GenerateToken(user),
            RefreshToken = rawToken,
            MustChangePassword = user.MustChangePassword
        };
    }
}
