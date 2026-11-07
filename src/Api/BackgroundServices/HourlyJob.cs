namespace Api.BackgroundServices;

public abstract class HourlyJob : BackgroundService
{
    private static readonly TimeSpan StartupDelay = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _clock;
    private readonly ILogger _logger;

    protected HourlyJob(IServiceScopeFactory scopeFactory, TimeProvider clock, ILogger logger)
    {
        _scopeFactory = scopeFactory;
        _clock = clock;
        _logger = logger;
    }

    protected abstract string Name { get; }

    protected abstract Task RunAsync(IServiceProvider services);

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
            await RunAsync(scope.ServiceProvider);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falló el proceso de {Job}.", Name);
        }
    }
}
