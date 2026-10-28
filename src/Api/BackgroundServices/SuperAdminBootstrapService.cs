namespace Api.BackgroundServices;

using Application.Interfaces;
using Application.Validation;
using Domain.Entities;
using Domain.Enums;

public class SuperAdminBootstrapService : IHostedService
{
    private const string DefaultFullName = "Super Admin";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<SuperAdminBootstrapService> _logger;

    public SuperAdminBootstrapService(
        IServiceScopeFactory scopeFactory,
        IConfiguration config,
        ILogger<SuperAdminBootstrapService> logger)
    {
        _scopeFactory = scopeFactory;
        _config = config;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await EnsureSuperAdminAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fallo la creacion del SuperAdmin inicial.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task EnsureSuperAdminAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        if (await users.AnyWithRoleAsync((int)RoleType.SuperAdmin))
            return;

        var email = _config["SuperAdmin:Email"]?.Trim();
        var password = _config["SuperAdmin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            _logger.LogWarning(
                "No hay ningun SuperAdmin. Para crearlo, configura SuperAdmin__Email y SuperAdmin__Password y reinicia la API.");
            return;
        }

        if (password.Length is < PasswordRules.MinLength or > PasswordRules.MaxLength)
        {
            _logger.LogError("No se creo el SuperAdmin: SuperAdmin__Password tiene que tener entre {Min} y {Max} caracteres.",
                PasswordRules.MinLength, PasswordRules.MaxLength);
            return;
        }

        if (await users.GetByEmailAsync(email) != null)
        {
            _logger.LogError("No se creo el SuperAdmin: ya existe un usuario con el email {Email}.", email);
            return;
        }

        await users.CreateAsync(new User
        {
            OrganizationId = null,
            RoleId = (int)RoleType.SuperAdmin,
            Email = email,
            FullName = _config["SuperAdmin:FullName"]?.Trim() is { Length: > 0 } name ? name : DefaultFullName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            IsActive = true,
            MustChangePassword = true
        });

        _logger.LogInformation(
            "SuperAdmin creado con el email {Email}. Tiene que cambiar la clave en el primer ingreso; ya podes borrar SuperAdmin__Password.",
            email);
    }
}
