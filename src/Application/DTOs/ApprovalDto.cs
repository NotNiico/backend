namespace Application.DTOs;

public class ApprovalDto
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public int? ApproverId { get; set; }
    public string? ApproverName { get; set; }
    public string Status { get; set; } = null!;
    public string? Comments { get; set; }
    public DateTime? DecidedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
