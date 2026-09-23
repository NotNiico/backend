namespace Domain.Entities;
public class CoworkingRate
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public int SpaceId { get; set; }
    public decimal HourlyPrice { get; set; }
    public decimal? DailyPrice { get; set; }
    public string Currency { get; set; } = "ARS";
    public DateTime UpdatedAt { get; set; }

    public Space Space { get; set; } = null!;
}
