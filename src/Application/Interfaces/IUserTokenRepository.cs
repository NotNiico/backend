namespace Application.Interfaces;

using Domain.Entities;
using Domain.Enums;

public interface IUserTokenRepository
{
    Task IssueAsync(int userId, UserTokenPurpose purpose, string tokenHash, DateTime expiresAt, string? newEmail = null);
    Task<UserToken?> GetUnusedAsync(string tokenHash, UserTokenPurpose purpose);
    Task<UserToken?> GetUnusedByUserAsync(int userId, UserTokenPurpose purpose);
    Task<bool> MarkUsedAsync(int id, DateTime usedAt);
    Task DeleteByUserAsync(int userId, UserTokenPurpose purpose);
}
