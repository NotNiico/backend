namespace Application.Interfaces;

using Domain.Entities;

public interface IPaymentRepository
{
    Task<int> CreateAsync(Payment payment);
    Task<Payment?> GetByReservationIdAsync(int reservationId);
    Task<IReadOnlyDictionary<int, Payment>> GetByReservationIdsAsync(IEnumerable<int> reservationIds);
    Task<bool> MarkApprovedAsync(int reservationId, string? mpPaymentId, string? mpStatusDetail);
}
