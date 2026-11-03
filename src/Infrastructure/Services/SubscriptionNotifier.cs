namespace Infrastructure.Services;

using System.Globalization;
using Application.Emails;
using Application.Interfaces;
using Application.Subscriptions;
using Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

public class SubscriptionNotifier : ISubscriptionNotifier
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("es-AR");

    private readonly IEmailService _email;
    private readonly IUserRepository _users;
    private readonly IConfiguration _config;
    private readonly ILogger<SubscriptionNotifier> _logger;

    public SubscriptionNotifier(IEmailService email, IUserRepository users, IConfiguration config, ILogger<SubscriptionNotifier> logger)
    {
        _email = email;
        _users = users;
        _config = config;
        _logger = logger;
    }

    public Task TrialEndingAsync(Organization organization, Plan trialPlan, Plan nextPlan, DateTime trialEndsAt, PlanUsage usage)
    {
        var details = Details(organization, trialPlan, nextPlan, usage,
            SubscriptionSchedule.DateText(trialEndsAt, organization.TimeZoneId));
        return AdministratorEmails.SendToAllAsync(_users, _logger, organization.Id, "prueba por terminar",
            admin => _email.SendTrialEndingAsync(admin.Email, admin.FullName, details));
    }

    public Task TrialEndedAsync(Organization organization, Plan trialPlan, Plan nextPlan, PlanUsage usage)
    {
        var details = Details(organization, trialPlan, nextPlan, usage, "");
        return AdministratorEmails.SendToAllAsync(_users, _logger, organization.Id, "prueba terminada",
            admin => _email.SendTrialEndedAsync(admin.Email, admin.FullName, details));
    }

    private TrialEmailDetails Details(Organization organization, Plan trialPlan, Plan nextPlan, PlanUsage usage, string dateText) =>
        new(
            OrganizationName: organization.Name,
            NextPlanName: nextPlan.Name,
            NextPlanPriceText: $"${nextPlan.MonthlyPrice.ToString("N0", Culture)} por mes",
            DateText: dateText,
            LostFeaturesText: PlanChange.JoinSpanish(PlanChange.LostFeatures(trialPlan, nextPlan)),
            ExceededLimitsText: PlanChange.JoinSpanish(PlanChange.ExceededLimits(nextPlan, usage)),
            SupportEmail: _config["Support:Email"] ?? "support@optimeet.com",
            Link: $"{_config["Frontend:BaseUrl"] ?? "http://localhost:5173"}/mi-plan");
}
