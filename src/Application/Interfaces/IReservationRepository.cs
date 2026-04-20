namespace Application.Interfaces;

using Domain.Entities;

public interface IReservationRepository
{
    Task<Reservation?> GetByIdAsync(int id, int organizationId);
    Task<IEnumerable<Reservation>> GetAllByOrganizationAsync(int organizationId);
    Task<IEnumerable<Reservation>> GetAllByUserAsync(int userId);
    Task<IEnumerable<ReservationResource>> GetResourcesAsync(int reservationId);
    Task<bool> HasOverlapAsync(int spaceId, DateTime start, DateTime end, int? excludeReservationId = null);
    Task<int> CreateAsync(Reservation reservation, IEnumerable<ReservationResource> resources);
    Task<bool> UpdateStatusAsync(int id, string status);
    Task<bool> DeleteAsync(int id, int organizationId);
}
