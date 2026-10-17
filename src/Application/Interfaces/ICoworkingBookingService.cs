namespace Application.Interfaces;

using Application.Payments;
using Domain.Entities;

public interface ICoworkingBookingService
{
    Task<PaymentAttempt> PayAsync(Reservation reservation, CardInput card);
}
