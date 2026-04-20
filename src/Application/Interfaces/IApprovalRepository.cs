namespace Application.Interfaces;

using Domain.Entities;

public interface IApprovalRepository
{
    Task<Approval?> GetByIdAsync(int id, int organizationId);
    Task<Approval?> GetByReservationIdAsync(int reservationId, int organizationId);
    Task<IEnumerable<Approval>> GetAllByOrganizationAsync(int organizationId, string? status = null);
    Task<int> CreateAsync(Approval approval);
    Task<bool> DecideAsync(int id, int approverId, string status, string? comments);
}
