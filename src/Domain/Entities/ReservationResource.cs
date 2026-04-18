namespace Domain.Entities;
public class ReservationResource
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public int ResourceId { get; set; }
    public int Quantity { get; set; }

    public Reservation Reservation { get; set; } = null!;
    public Resource Resource { get; set; } = null!;
}