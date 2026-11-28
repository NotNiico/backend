namespace Infrastructure.Auth;

using Application.Auth;
using Application.Interfaces;
using Domain.Enums;
using Google.Apis.Auth;
using Microsoft.Extensions.Configuration;

public class GoogleIdentityValidator : IExternalIdentityValidator
{
    private readonly IConfiguration _config;

    public GoogleIdentityValidator(IConfiguration config)
    {
        _config = config;
    }

    public async Task<ExternalIdentity?> ValidateAsync(ExternalProvider provider, string idToken)
    {
        var clientId = _config["Google:ClientId"];
        if (provider != ExternalProvider.Google || string.IsNullOrWhiteSpace(clientId))
            throw new InvalidOperationException(ExternalSignIn.NotConfigured);

        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(
                idToken,
                new GoogleJsonWebSignature.ValidationSettings { Audience = [clientId] });

            if (string.IsNullOrWhiteSpace(payload.Subject) || string.IsNullOrWhiteSpace(payload.Email))
                return null;

            return new ExternalIdentity(payload.Subject, payload.Email, payload.EmailVerified, payload.Name);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
