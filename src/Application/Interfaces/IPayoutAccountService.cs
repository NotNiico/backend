namespace Application.Interfaces;

using Application.DTOs.Payouts;

public interface IPayoutAccountService
{
    Task<PayoutAccountDto?> GetActiveAsync(int organizationId);
    Task<PayoutAccountDto> ReplaceAsync(int organizationId, int userId, UpdatePayoutAccountDto dto);
}
