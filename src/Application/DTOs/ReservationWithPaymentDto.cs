namespace Application.DTOs;

public class ReservationWithPaymentDto : ReservationDto
{
    public ReservationPaymentDto? Payment { get; set; }
}
