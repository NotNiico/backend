namespace Application.Interfaces;

using Domain.Entities;

public interface IReservationNotifier
{
    Task PaymentApprovedAsync(Reservation reservation, Payment payment);
    Task ApprovedAsync(Reservation reservation, Payment payment);
    Task RejectedAsync(Reservation reservation, Payment payment, string? comments);
    Task CancelledAsync(Reservation reservation, Payment payment, bool refunded);
    Task CancelledByOrganizationAsync(Reservation reservation, Payment payment);
    Task LapsedAsync(Reservation reservation, Payment payment);
}
