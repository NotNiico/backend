namespace Api.BackgroundServices;

using Application.Interfaces;

public class MonthlyPayoutService : HourlyJob
{
    public MonthlyPayoutService(
        IServiceScopeFactory scopeFactory,
        TimeProvider clock,
        ILogger<MonthlyPayoutService> logger)
        : base(scopeFactory, clock, logger)
    {
    }

    protected override string Name => "liquidaciones mensuales";

    protected override Task RunAsync(IServiceProvider services) =>
        services.GetRequiredService<IPayoutService>().RunMonthlyAsync();
}
