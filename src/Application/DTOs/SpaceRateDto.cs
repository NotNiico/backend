namespace Application.DTOs;

public class SpaceRateDto
{
    public int SpaceId { get; set; }
    public string SpaceName { get; set; } = null!;
    public int MinDurationMinutes { get; set; }
    public int MaxDurationMinutes { get; set; }
    public bool CoworkingPublicEnabled { get; set; }
    public decimal? HourlyPrice { get; set; }
    public decimal? DailyPrice { get; set; }
    public string Currency { get; set; } = "ARS";
    public DateTime? UpdatedAt { get; set; }
    public List<BusinessHoursDto> BusinessHours { get; set; } = [];
}
