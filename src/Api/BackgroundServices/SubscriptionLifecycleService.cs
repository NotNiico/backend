namespace Api.BackgroundServices;

using Application.Interfaces;

public class SubscriptionLifecycleService : HourlyJob
{
    public SubscriptionLifecycleService(
        IServiceScopeFactory scopeFactory,
        TimeProvider clock,
        ILogger<SubscriptionLifecycleService> logger)
        : base(scopeFactory, clock, logger)
    {
    }

    protected override string Name => "ciclo de vida de las suscripciones";

    protected override Task RunAsync(IServiceProvider services) =>
        services.GetRequiredService<ISubscriptionBillingService>().RunLifecycleAsync();
}
