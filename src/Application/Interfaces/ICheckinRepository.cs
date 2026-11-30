namespace Application.Interfaces;

using Domain.Entities;

public interface ICheckinRepository
{
    Task<Checkin?> GetByIdAsync(int id, int organizationId);
    Task<Checkin?> GetByReservationIdAsync(int reservationId, int organizationId);
    Task<Checkin?> GetByCodeAsync(string code, int organizationId);
    Task<int> CreateAsync(Checkin checkin);
    Task<bool> MarkCheckedInAsync(int id);
}
