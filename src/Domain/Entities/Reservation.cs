namespace Domain.Entities;
public class Reservation
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public int UserId { get; set; }
    public int? SpaceId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string? Purpose { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; }

    public User User { get; set; } = null!;
    public Space? Space { get; set; }
    public ICollection<ReservationResource> ReservationResources { get; set; } = new List<ReservationResource>();
    public Approval? Approval { get; set; }
    public Checkin? Checkin { get; set; }
}