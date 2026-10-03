namespace Application.Interfaces;

using Application.DTOs;
using Application.Sorting;
using Domain.Entities;

public interface IApprovalRepository
{
    Task<Approval?> GetByIdAsync(int id, int organizationId);
    Task<Approval?> GetByReservationIdAsync(int reservationId, int organizationId);
    Task<PagedResult<Approval>> GetAllByOrganizationAsync(int organizationId, string? status, string? search, int page, int pageSize, ReservationSort? sort = null);
    Task<int> CreateAsync(Approval approval);
    Task<bool> DecideAsync(int id, int approverId, string status, string? comments);
}
