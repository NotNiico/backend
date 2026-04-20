namespace Application.DTOs;

public class CheckinDto
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public string QrToken { get; set; } = null!;
    public DateTime? CheckedInAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
