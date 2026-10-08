namespace Application.Interfaces;

using Application.DTOs;

public interface IDashboardRepository
{
    Task<DashboardDto> GetSummaryAsync(int organizationId, DateOnly? date = null);
    Task<CalendarDto> GetCalendarAsync(int organizationId, DateOnly from, DateOnly to, string? type);
}
