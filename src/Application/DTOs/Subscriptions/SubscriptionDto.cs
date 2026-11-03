namespace Application.DTOs.Subscriptions;

using System.ComponentModel.DataAnnotations;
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

    public static decimal EffectiveMonthlyPrice(Subscription s) =>
        s.IsComplimentary ? 0 : s.CustomMonthlyPrice ?? s.Plan.MonthlyPrice;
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

public class SubscriptionDto : SubscriptionSummaryDto
{
    public PlanDto Plan { get; set; } = null!;
    public DateTime CurrentPeriodStart { get; set; }
    public string? NextPlanName { get; set; }
    public PlanUsageDto Usage { get; set; } = null!;
    public List<SubscriptionEventDto> Events { get; set; } = [];

    public static SubscriptionDto Build(
        Subscription s, PlanUsage usage, IEnumerable<SubscriptionEvent> events, Plan? planAfterTrial = null)
    {
        var summary = From(s);
        return new SubscriptionDto
        {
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
