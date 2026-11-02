namespace Application.DTOs.Subscriptions;

using System.ComponentModel.DataAnnotations;
using Domain.Entities;

public class PlanDto
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public decimal MonthlyPrice { get; set; }
    public string Currency { get; set; } = null!;
    public int? MaxSpaces { get; set; }
    public int? MaxResources { get; set; }
    public int? MaxUsers { get; set; }
    public bool CoworkingEnabled { get; set; }
    public bool CheckinEnabled { get; set; }
    public bool ReportsEnabled { get; set; }
    public int? TrialDays { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }

    public static PlanDto From(Plan p) => new()
    {
        Id = p.Id,
        Code = p.Code,
        Name = p.Name,
        MonthlyPrice = p.MonthlyPrice,
        Currency = p.Currency,
        MaxSpaces = p.MaxSpaces,
        MaxResources = p.MaxResources,
        MaxUsers = p.MaxUsers,
        CoworkingEnabled = p.CoworkingEnabled,
        CheckinEnabled = p.CheckinEnabled,
        ReportsEnabled = p.ReportsEnabled,
        TrialDays = p.TrialDays,
        SortOrder = p.SortOrder,
        IsActive = p.IsActive
    };
}

public class UpdatePlanDto
{
    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = null!;

    [Range(0, 100_000_000)]
    public decimal MonthlyPrice { get; set; }

    [Range(0, 100_000)]
    public int? MaxSpaces { get; set; }

    [Range(0, 100_000)]
    public int? MaxResources { get; set; }

    [Range(1, 100_000)]
    public int? MaxUsers { get; set; }

    public bool CoworkingEnabled { get; set; }
    public bool CheckinEnabled { get; set; }
    public bool ReportsEnabled { get; set; }

    [Range(1, 365)]
    public int? TrialDays { get; set; }

    [Range(0, 1000)]
    public int SortOrder { get; set; }

    public bool IsActive { get; set; }
}
