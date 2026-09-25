namespace Application.DTOs;

public class UpsertCoworkingRateDto
{
    public decimal HourlyPrice { get; set; }
    public decimal? DailyPrice { get; set; }
}
