namespace Domain.Entities;
public class CoworkingRate
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public int SpaceId { get; set; }
    public string Period { get; set; } = null!;
    public decimal Price { get; set; }
    public string Currency { get; set; } = "ARS";
    public bool IsActive { get; set; }

    public Space Space { get; set; } = null!;
}