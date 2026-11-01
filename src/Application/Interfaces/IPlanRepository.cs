namespace Application.Interfaces;

using Domain.Entities;

public interface IPlanRepository
{
    Task<IEnumerable<Plan>> GetAllAsync(bool includeInactive);
    Task<Plan?> GetByIdAsync(int id);
    Task<Plan?> GetByCodeAsync(string code);
    Task<bool> UpdateAsync(Plan plan);
}
