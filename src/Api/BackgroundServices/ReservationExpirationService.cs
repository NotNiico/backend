namespace Api.BackgroundServices;

using Application.Interfaces;
using Application.Time;

public class ReservationExpirationService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _clock;
    private readonly ILogger<ReservationExpirationService> _logger;

    public ReservationExpirationService(
        IServiceScopeFactory scopeFactory,
        TimeProvider clock,
        ILogger<ReservationExpirationService> logger)
    {
        _scopeFactory = scopeFactory;
        _clock = clock;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await ExpireOnceAsync();

            try
            {
                await Task.Delay(Interval, _clock, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task ExpireOnceAsync()
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var reservations = scope.ServiceProvider.GetRequiredService<IReservationRepository>();

            var expired = await reservations.ExpirePendingAsync(_clock.UtcNow());

            if (expired > 0)
                _logger.LogInformation("Expiradas {Count} reservas pendientes vencidas.", expired);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fallo la expiracion de reservas pendientes.");
        }
    }
}
