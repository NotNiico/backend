namespace Api.BackgroundServices;

using Application.Interfaces;

public class MonthlyPayoutService : BackgroundService
{
    private static readonly TimeSpan StartupDelay = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _clock;
    private readonly ILogger<MonthlyPayoutService> _logger;

    public MonthlyPayoutService(
        IServiceScopeFactory scopeFactory,
        TimeProvider clock,
        ILogger<MonthlyPayoutService> logger)
    {
        _scopeFactory = scopeFactory;
        _clock = clock;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(StartupDelay, _clock, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            await RunOnceAsync();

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

    private async Task RunOnceAsync()
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var payouts = scope.ServiceProvider.GetRequiredService<IPayoutService>();
            await payouts.RunMonthlyAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falló el proceso de liquidaciones mensuales.");
        }
    }
}
