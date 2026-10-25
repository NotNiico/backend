namespace Application.Interfaces;

using Application.Payments;
using Domain.Entities;

public interface ICoworkingBookingService
{
    Task<PaymentAttempt> PayAsync(Reservation reservation, CardInput card);
    Task ApproveAsync(Approval approval, int approverId, string? comments);
    Task RejectAsync(Approval approval, int approverId, string? comments);
    Task<CancellationOutcome> CancelAsync(Reservation reservation);
    Task<CancellationOutcome> CancelByOrganizationAsync(Reservation reservation);
    Task ExpireUnansweredAsync(int reservationId);
}
