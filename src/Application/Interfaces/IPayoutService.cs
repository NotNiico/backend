namespace Application.Interfaces;

using Application.DTOs.Payouts;

public interface IPayoutService
{
    Task<PayoutDto> PayOutNowAsync(int organizationId, int requestedByUserId);
    Task RunMonthlyAsync();
    Task<decimal> AvailableAsync(int organizationId);
}
