namespace Application.DTOs.Subscriptions;

using System.ComponentModel.DataAnnotations;
using Application.Payments;
using Application.Subscriptions;
using Domain.Entities;
using Domain.Enums;

public class SubscriptionSummaryDto
{
    public int PlanId { get; set; }
    public string PlanCode { get; set; } = null!;
    public string PlanName { get; set; } = null!;
    public SubscriptionStatus Status { get; set; }
    public DateTime CurrentPeriodEnd { get; set; }
    public DateTime? TrialEndsAt { get; set; }
    public bool IsComplimentary { get; set; }
    public decimal? CustomMonthlyPrice { get; set; }
    public decimal MonthlyPrice { get; set; }

    public static SubscriptionSummaryDto From(Subscription s) => new()
    {
        PlanId = s.PlanId,
        PlanCode = s.Plan.Code,
        PlanName = s.Plan.Name,
        Status = s.Status,
        CurrentPeriodEnd = s.CurrentPeriodEnd,
        TrialEndsAt = s.TrialEndsAt,
        IsComplimentary = s.IsComplimentary,
        CustomMonthlyPrice = s.CustomMonthlyPrice,
        MonthlyPrice = EffectiveMonthlyPrice(s)
    };

    public static decimal EffectiveMonthlyPrice(Subscription s) => SubscriptionPricing.EffectivePrice(s);
}

public class PlanUsageItemDto
{
    public int Used { get; set; }
    public int? Max { get; set; }
    public bool AtLimit => Max is int max && Used >= max;
}

public class PlanUsageDto
{
    public PlanUsageItemDto Spaces { get; set; } = null!;
    public PlanUsageItemDto Resources { get; set; } = null!;
    public PlanUsageItemDto Users { get; set; } = null!;
    public int ActiveUsers { get; set; }
    public int InvitedUsers { get; set; }
}

public class SubscriptionEventDto
{
    public SubscriptionEventKind Kind { get; set; }
    public string? FromPlanName { get; set; }
    public string? ToPlanName { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class InvoiceDto
{
    public int Id { get; set; }
    public string Number { get; set; } = null!;
    public InvoiceKind Kind { get; set; }
    public InvoiceStatus Status { get; set; }
    public string? PlanName { get; set; }
    public string? OrganizationName { get; set; }
    public int OrganizationId { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public decimal Amount { get; set; }
    public string? CardBrand { get; set; }
    public string? CardLast4 { get; set; }
    public int AttemptCount { get; set; }
    public string? FailureMessage { get; set; }
    public DateTime DueAt { get; set; }
    public DateTime SuspendsAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public bool PaidOutOfBand { get; set; }
    public DateTime CreatedAt { get; set; }

    public static InvoiceDto From(SubscriptionInvoice i) => new()
    {
        Id = i.Id,
        Number = i.Number,
        Kind = i.Kind,
        Status = i.Status,
        PlanName = i.PlanName,
        OrganizationName = i.OrganizationName,
        OrganizationId = i.OrganizationId,
        PeriodStart = i.PeriodStart,
        PeriodEnd = i.PeriodEnd,
        Amount = i.Amount,
        CardBrand = i.CardBrand,
        CardLast4 = i.CardLast4,
        AttemptCount = i.AttemptCount,
        FailureMessage = i.Status == InvoiceStatus.Pending && i.StatusDetail is string detail
            ? SimulatedCardRules.MessageFor(detail)
            : null,
        DueAt = i.DueAt,
        SuspendsAt = SubscriptionSchedule.SuspendsAt(i.DueAt),
        PaidAt = i.PaidAt,
        PaidOutOfBand = i.PaidOutOfBand,
        CreatedAt = i.CreatedAt
    };
}

public class SavedCardDto
{
    public string Brand { get; set; } = null!;
    public string Last4 { get; set; } = null!;
}

public class SubscriptionDto : SubscriptionSummaryDto
{
    public PlanDto Plan { get; set; } = null!;
    public DateTime CurrentPeriodStart { get; set; }
    public string? NextPlanName { get; set; }
    public string? PendingPlanName { get; set; }
    public bool CancelAtPeriodEnd { get; set; }
    public SavedCardDto? Card { get; set; }
    public InvoiceDto? PendingInvoice { get; set; }
    public PlanUsageDto Usage { get; set; } = null!;
    public List<SubscriptionEventDto> Events { get; set; } = [];

    public static SubscriptionDto Build(
        Subscription s, PlanUsage usage, IEnumerable<SubscriptionEvent> events, Plan? planAfterTrial = null,
        SubscriptionInvoice? pendingInvoice = null)
    {
        var summary = From(s);
        return new SubscriptionDto
        {
            PendingPlanName = s.PendingPlan?.Name,
            CancelAtPeriodEnd = s.CancelAtPeriodEnd,
            Card = s.CardLast4 is string last4 ? new SavedCardDto { Brand = s.CardBrand ?? "", Last4 = last4 } : null,
            PendingInvoice = pendingInvoice is null ? null : InvoiceDto.From(pendingInvoice),
            PlanId = summary.PlanId,
            PlanCode = summary.PlanCode,
            PlanName = summary.PlanName,
            Status = summary.Status,
            CurrentPeriodEnd = summary.CurrentPeriodEnd,
            TrialEndsAt = summary.TrialEndsAt,
            IsComplimentary = summary.IsComplimentary,
            CustomMonthlyPrice = summary.CustomMonthlyPrice,
            MonthlyPrice = summary.MonthlyPrice,
            Plan = PlanDto.From(s.Plan),
            CurrentPeriodStart = s.CurrentPeriodStart,
            NextPlanName = s.Status == SubscriptionStatus.Trial ? planAfterTrial?.Name : null,
            Usage = new PlanUsageDto
            {
                Spaces = new PlanUsageItemDto { Used = usage.Spaces, Max = s.Plan.MaxSpaces },
                Resources = new PlanUsageItemDto { Used = usage.Resources, Max = s.Plan.MaxResources },
                Users = new PlanUsageItemDto { Used = usage.Users, Max = s.Plan.MaxUsers },
                ActiveUsers = usage.ActiveUsers,
                InvitedUsers = usage.InvitedUsers
            },
            Events = events
                .Where(e => e.Kind != SubscriptionEventKind.TrialEndingNotified)
                .Select(e => new SubscriptionEventDto
                {
                    Kind = e.Kind,
                    FromPlanName = e.FromPlanName,
                    ToPlanName = e.ToPlanName,
                    Note = e.Note,
                    CreatedAt = e.CreatedAt
                })
                .ToList()
        };
    }
}

public class AssignPlanDto
{
    [Required]
    public int PlanId { get; set; }

    public bool IsComplimentary { get; set; }

    [Range(0, 100_000_000)]
    public decimal? CustomMonthlyPrice { get; set; }
}
