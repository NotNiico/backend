namespace Application.Interfaces;

using Application.DTOs;

public interface IDashboardRepository
{
    Task<DashboardDto> GetSummaryAsync(int organizationId, DateOnly? date = null);
}
