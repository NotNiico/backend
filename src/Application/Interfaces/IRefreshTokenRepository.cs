namespace Application.Interfaces;

using Domain.Entities;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenAsync(string token);
    Task<int> CreateAsync(RefreshToken refreshToken);
    Task<bool> RevokeAsync(string token);
    Task RevokeAllByUserAsync(int userId);
}
