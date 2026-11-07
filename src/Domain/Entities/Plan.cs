namespace Domain.Entities;

public class Plan
{
    public const string DemoCode = "Demo";
    public const string LiteCode = "Lite";
    public const string ProCode = "Pro";
    public const string PremiumCode = "Premium";

    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public decimal MonthlyPrice { get; set; }
    public string Currency { get; set; } = "ARS";
    public int? MaxSpaces { get; set; }
    public int? MaxResources { get; set; }
    public int? MaxUsers { get; set; }
    public bool CoworkingEnabled { get; set; }
    public bool CheckinEnabled { get; set; }
    public bool ReportsEnabled { get; set; }
    public int? TrialDays { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
    public DateTime UpdatedAt { get; set; }
}
