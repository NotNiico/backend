namespace Application.Interfaces;

using Application.Auth;
using Domain.Enums;

public interface IExternalIdentityValidator
{
    Task<ExternalIdentity?> ValidateAsync(ExternalProvider provider, string idToken);
}
