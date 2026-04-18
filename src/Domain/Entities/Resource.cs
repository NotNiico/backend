namespace Domain.Entities;
public class Resource
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public string Name { get; set; } = null!;
    public string Category { get; set; } = null!;
    public string? Description { get; set; }
    public int Quantity { get; set; }
    public bool RequiresApproval { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

    public Organization Organization { get; set; } = null!;
    public ICollection<ReservationResource> ReservationResources { get; set; } = new List<ReservationResource>();
}