namespace Application.Interfaces;

using Domain.Entities;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByHashAsync(string tokenHash);
    Task<int> CreateAsync(RefreshToken refreshToken);
    Task<bool> RevokeAsync(string tokenHash);
    Task RevokeAllByUserAsync(int userId);
}
