namespace Domain.Entities;
public class Approval
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public int ReservationId { get; set; }
    public int? ApproverId { get; set; }
    public string Status { get; set; } = "Pending";
    public string? Comments { get; set; }
    public DateTime? DecidedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public Reservation Reservation { get; set; } = null!;
    public User? Approver { get; set; }
}