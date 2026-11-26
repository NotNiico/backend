namespace Application.Interfaces;

using Application.Reports;

public interface IReportRepository
{
    Task<ReportData> GetOccupancyDataAsync(int organizationId, DateTime from, DateTime to);
}
