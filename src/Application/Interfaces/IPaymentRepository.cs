namespace Application.Interfaces;

using Application.Payments;
using Domain.Entities;

public interface IPaymentRepository
{
    Task<int> CreateAsync(Payment payment);
    Task<Payment?> GetByReservationIdAsync(int reservationId);
    Task<IReadOnlyDictionary<int, Payment>> GetByReservationIdsAsync(IEnumerable<int> reservationIds);
    Task<bool> MarkApprovedAsync(int reservationId, string? providerPaymentId, string? statusDetail, CardInput? card, DateTime paidAt, FeeSplit fee, IReadOnlyList<LedgerEntry> entries);
    Task<bool> MarkRejectedAsync(int reservationId, string statusDetail, CardInput card);
    Task<bool> MarkRefundedAsync(int reservationId, DateTime refundedAt, IReadOnlyList<LedgerEntry> entries);
}
