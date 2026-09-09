namespace Application.Interfaces;

using Application.DTOs;
using Domain.Entities;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id);
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByInvitationTokenAsync(string token);
    Task<User?> GetByResetTokenAsync(string token);
    Task<PagedResult<User>> GetAllByOrganizationAsync(int organizationId, string? search, string? role, string? status, int page, int pageSize);
    Task<int> CreateAsync(User user);
    Task<bool> UpdateAsync(User user);
    Task<bool> UpdatePasswordAsync(int id, string passwordHash);
    Task<bool> UpdateInvitationTokenAsync(int id, string? token, DateTime? expiry);
    Task<bool> UpdateResetTokenAsync(int id, string? token, DateTime? expiry);
    Task<bool> ActivateAsync(int id, string passwordHash);
    Task<bool> DeleteAsync(int id);
}