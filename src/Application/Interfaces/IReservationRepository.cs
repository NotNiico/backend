namespace Application.Interfaces;

using Application.DTOs;
using Application.Sorting;
using Domain.Entities;
using Domain.Enums;

public interface IReservationRepository
{
    Task<Reservation?> GetByIdAsync(int id, int organizationId);
    Task<IEnumerable<Reservation>> GetAllByOrganizationAsync(int organizationId);
    Task<IEnumerable<Reservation>> GetAllByUserAsync(int userId, int organizationId);
    Task<IEnumerable<Reservation>> GetAllByUserIdAsync(int userId);
    Task<Reservation?> GetByIdForUserAsync(int id, int userId);
    Task<PagedResult<Reservation>> GetFilteredAsync(int organizationId, int? userId, string[]? statuses, DateTime? from, DateTime? to, ReservationType? type, string? search, ReservationListType? listType, ReservationOrigin? origin, DateTime utcNow, int page, int pageSize, ReservationSort? sort = null);
    Task<bool> HasSpaceOverlapAsync(int spaceId, DateTime start, DateTime end, int? excludeReservationId = null);
    Task<int> GetPeakReservedQuantityAsync(int resourceId, DateTime start, DateTime end, int? excludeReservationId = null);
    Task<IEnumerable<Reservation>> GetActiveByTargetInRangeAsync(ReservationType type, int targetId, DateTime from, DateTime to, int organizationId);
    Task<int> CreateAsync(Reservation reservation);
    Task<bool> UpdateStatusAsync(int id, string status, int organizationId);
    Task<bool> DeleteAsync(int id, int organizationId);
    Task<IReadOnlyList<int>> GetPaidRequestIdsToExpireAsync(DateTime utcNow);
    Task<int> ExpirePendingAsync(DateTime utcNow);
}
