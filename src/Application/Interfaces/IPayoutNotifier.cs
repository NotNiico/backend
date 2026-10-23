namespace Application.Interfaces;

using Domain.Entities;

public interface IPayoutNotifier
{
    Task AccountChangedAsync(Organization organization, PayoutAccount account, User changedBy);
    Task PayoutSentAsync(Organization organization, Payout payout, PayoutAccount account, string periodText);
    Task AccountMissingAsync(Organization organization, decimal available);
}
