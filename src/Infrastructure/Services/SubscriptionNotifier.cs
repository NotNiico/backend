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

    private const string KeptData =
        "Los datos se conservan: espacios, recursos, usuarios y reservas siguen ahí, pero mientras tanto no se pueden " +
        "crear ni modificar, y los espacios de coworking no se muestran en la web pública.";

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

    private string Link => $"{_config["Frontend:BaseUrl"] ?? "http://localhost:5173"}/mi-plan";

    private static string Money(decimal amount) => $"${amount.ToString("N0", Culture)}";

    private static string Date(DateTime utc, Organization org) => SubscriptionSchedule.DateText(utc, org.TimeZoneId);

    public Task TrialEndingAsync(Organization organization, Plan trialPlan, Plan nextPlan, DateTime trialEndsAt, PlanUsage usage)
    {
        var details = TrialDetails(organization, trialPlan, nextPlan, usage, Date(trialEndsAt, organization));
        return AdministratorEmails.SendToAllAsync(_users, _logger, organization.Id, "prueba por terminar",
            admin => _email.SendTrialEndingAsync(admin.Email, admin.FullName, details));
    }

    public Task TrialEndedAsync(Organization organization, Plan trialPlan, Plan nextPlan, PlanUsage usage, DateTime paymentDeadline)
    {
        var details = TrialDetails(organization, trialPlan, nextPlan, usage, Date(paymentDeadline, organization));
        return AdministratorEmails.SendToAllAsync(_users, _logger, organization.Id, "prueba terminada",
            admin => _email.SendTrialEndedAsync(admin.Email, admin.FullName, details));
    }

    public Task PaymentReceivedAsync(Organization organization, SubscriptionInvoice invoice)
    {
        var paidWith = invoice.PaidOutOfBand
            ? "Pago registrado por Optimeet."
            : $"Tarjeta {invoice.CardBrand} terminada en {invoice.CardLast4}.";

        return Send(organization, "pago recibido", new SubscriptionNotice(
            $"Pago recibido: plan {invoice.PlanName}",
            "Pago recibido",
            [
                $"Se cobró {Money(invoice.Amount)} por el plan {invoice.PlanName} de {organization.Name}, del " +
                $"{Date(invoice.PeriodStart, organization)} al {Date(invoice.PeriodEnd, organization)}.",
                $"Factura Nº {invoice.Number}. {paidWith}",
            ],
            "Ver mi plan",
            Link));
    }

    public Task PaymentFailedAsync(Organization organization, SubscriptionInvoice invoice, string? reason, bool willRetry)
    {
        var paragraphs = new List<string>
        {
            $"No se pudo cobrar la factura Nº {invoice.Number} de {Money(invoice.Amount)} por el plan {invoice.PlanName} de {organization.Name}."
        };
        if (!string.IsNullOrWhiteSpace(reason)) paragraphs.Add($"Motivo: {reason}");
        if (willRetry) paragraphs.Add("El cobro se vuelve a intentar automáticamente en los próximos días.");
        paragraphs.Add(
            $"Hay tiempo hasta el {Date(SubscriptionSchedule.SuspendsAt(invoice.DueAt), organization)} para pagarla desde Mi plan, " +
            "con la tarjeta registrada o con otra. Después, la cuenta queda suspendida hasta regularizarla.");

        return Send(organization, "pago pendiente", new SubscriptionNotice(
            "No se pudo cobrar la suscripción de Optimeet", "Pago pendiente", paragraphs, "Pagar desde Mi plan", Link));
    }

    public Task SuspendedAsync(Organization organization, string planName) =>
        Send(organization, "suscripción suspendida", new SubscriptionNotice(
            "La suscripción de Optimeet quedó suspendida",
            "Suscripción suspendida",
            [
                $"Como no se pudo cobrar el plan {planName}, la cuenta de {organization.Name} quedó suspendida.",
                KeptData,
                "Para reactivarla, se puede pagar desde Mi plan.",
            ],
            "Pagar desde Mi plan",
            Link));

    public Task PlanChangedAsync(Organization organization, Plan from, Plan to, decimal charged)
    {
        var paragraphs = new List<string> { $"{organization.Name} pasó del plan {from.Name} al plan {to.Name}." };
        if (charged > 0) paragraphs.Add($"Se cobró {Money(charged)} por la diferencia hasta el fin del período.");

        return Send(organization, "cambio de plan", new SubscriptionNotice(
            $"Tu plan cambió a {to.Name}", "Cambio de plan", paragraphs, "Ver mi plan", Link));
    }

    public Task PlanScheduledAsync(Organization organization, Plan from, Plan to, DateTime effectiveAt)
    {
        var date = Date(effectiveAt, organization);
        var paragraphs = new List<string>
        {
            $"El plan de {organization.Name} pasa de {from.Name} a {to.Name} el {date}, al terminar el período ya pago. Hasta entonces sigue todo igual."
        };
        var lost = PlanChange.LostFeatures(from, to);
        if (lost.Count > 0) paragraphs.Add($"El plan {to.Name} no incluye {PlanChange.JoinSpanish(lost)}.");
        paragraphs.Add("El cambio se puede deshacer desde Mi plan hasta esa fecha.");

        return Send(organization, "cambio de plan programado", new SubscriptionNotice(
            $"Tu plan pasa a {to.Name} el {date}", "Cambio de plan programado", paragraphs, "Ver mi plan", Link));
    }

    public Task CancellationScheduledAsync(Organization organization, DateTime endsAt)
    {
        var date = Date(endsAt, organization);
        return Send(organization, "cancelación programada", new SubscriptionNotice(
            $"La suscripción de Optimeet se cancela el {date}",
            "Cancelación programada",
            [
                $"La suscripción de {organization.Name} se cancela el {date}, al terminar el período ya pago.",
                KeptData,
                "La cancelación se puede deshacer desde Mi plan hasta esa fecha.",
            ],
            "Ver mi plan",
            Link));
    }

    private Task Send(Organization organization, string what, SubscriptionNotice notice) =>
        AdministratorEmails.SendToAllAsync(_users, _logger, organization.Id, what,
            admin => _email.SendSubscriptionNoticeAsync(admin.Email, admin.FullName, notice));

    private TrialEmailDetails TrialDetails(Organization organization, Plan trialPlan, Plan nextPlan, PlanUsage usage, string dateText) =>
        new(
            OrganizationName: organization.Name,
            NextPlanName: nextPlan.Name,
            NextPlanPriceText: $"{Money(nextPlan.MonthlyPrice)} por mes",
            DateText: dateText,
            LostFeaturesText: PlanChange.JoinSpanish(PlanChange.LostFeatures(trialPlan, nextPlan)),
            ExceededLimitsText: PlanChange.JoinSpanish(PlanChange.ExceededLimits(nextPlan, usage)),
            Link: Link);
}
