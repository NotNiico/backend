namespace Application.Interfaces;

using Domain.Entities;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id);
    Task<User?> GetByEmailAsync(string email);
    Task<IEnumerable<User>> GetAllByOrganizationAsync(int organizationId);
    Task<int> CreateAsync(User user);
    Task<bool> UpdateAsync(User user);
    Task<bool> UpdatePasswordAsync(int id, string passwordHash);
    Task<bool> DeleteAsync(int id);
}