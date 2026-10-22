namespace Application.Interfaces;

using Domain.Entities;

public interface IPayoutNotifier
{
    Task AccountChangedAsync(Organization organization, PayoutAccount account, User changedBy);
}
