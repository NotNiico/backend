namespace Application.Interfaces;

using Domain.Entities;

public interface ICoworkingBookingService
{
    Task<Reservation> ConfirmPaymentAsync(int reservationId, string? mpPaymentId = null, string? mpStatusDetail = null);
}
