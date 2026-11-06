namespace Application.DTOs.Subscriptions;

using System.ComponentModel.DataAnnotations;
using Application.Payments;
using Application.Subscriptions;
using Domain.Entities;
using Domain.Enums;

public class CardDto
{
    [Required]
    [RegularExpression("^(Visa|Mastercard|Amex)$")]
    public string CardBrand { get; set; } = null!;

    [Required]
    [RegularExpression("^[0-9]{4}$")]
    public string CardLast4 { get; set; } = null!;

    public CardInput ToCard() => new(CardBrand, CardLast4);
}

public class PaySubscriptionDto
{
    public int? PlanId { get; set; }
    public CardDto? Card { get; set; }
}

public class ChangePlanDto
{
    [Required]
    public int PlanId { get; set; }

    public CardDto? Card { get; set; }
}

public class UpdateCardDto
{
    [Required]
    public CardDto Card { get; set; } = null!;
}

public class CancellationDto
{
    public bool Cancel { get; set; }
}

public class SubscriptionStatusDto
{
    public SubscriptionStatus Status { get; set; }
    public string PlanName { get; set; } = null!;
    public DateTime? TrialEndsAt { get; set; }
    public DateTime CurrentPeriodEnd { get; set; }
    public bool CancelAtPeriodEnd { get; set; }
    public DateTime? SuspendsAt { get; set; }

    public static SubscriptionStatusDto From(Subscription s, SubscriptionInvoice? pending) => new()
    {
        Status = s.Status,
        PlanName = s.Plan.Name,
        TrialEndsAt = s.Status == SubscriptionStatus.Trial ? s.TrialEndsAt : null,
        CurrentPeriodEnd = s.CurrentPeriodEnd,
        CancelAtPeriodEnd = s.CancelAtPeriodEnd,
        SuspendsAt = s.Status == SubscriptionStatus.PastDue && pending is not null
            ? SubscriptionSchedule.SuspendsAt(pending.DueAt)
            : null
    };
}

public class SubscriptionsOverviewDto
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public decimal MonthlyRecurringRevenue { get; set; }
    public decimal CollectedInPeriod { get; set; }
    public decimal Outstanding { get; set; }
    public Dictionary<SubscriptionStatus, int> ByStatus { get; set; } = [];
    public int Complimentary { get; set; }
    public List<InvoiceDto> Invoices { get; set; } = [];

    public static SubscriptionsOverviewDto Build(
        IEnumerable<Subscription> subscriptions, IEnumerable<SubscriptionInvoice> invoices, DateTime from, DateTime to)
    {
        var subs = subscriptions.ToList();
        var list = invoices.ToList();

        return new SubscriptionsOverviewDto
        {
            From = from,
            To = to,
            MonthlyRecurringRevenue = subs
                .Where(s => s.Status is SubscriptionStatus.Active or SubscriptionStatus.PastDue && !s.IsComplimentary)
                .Sum(SubscriptionPricing.EffectivePrice),
            CollectedInPeriod = list
                .Where(i => i.Status == InvoiceStatus.Paid && i.PaidAt >= from && i.PaidAt < to)
                .Sum(i => i.Amount),
            Outstanding = list.Where(i => i.Status == InvoiceStatus.Pending).Sum(i => i.Amount),
            ByStatus = Enum.GetValues<SubscriptionStatus>().ToDictionary(status => status, status => subs.Count(s => s.Status == status)),
            Complimentary = subs.Count(s => s.IsComplimentary && s.Status != SubscriptionStatus.Cancelled),
            Invoices = list.Select(InvoiceDto.From).ToList()
        };
    }
}
