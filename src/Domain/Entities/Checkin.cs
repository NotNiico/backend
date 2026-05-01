namespace Domain.Entities;
public class Checkin
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public int ReservationId { get; set; }
    public string QrToken { get; set; } = null!;
    public DateTime? CheckedInAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public Reservation Reservation { get; set; } = null!;
}