namespace Application.Auth;

using Domain.Entities;
using Domain.Enums;

public enum ExternalSignInAction
{
    SignIn,
    Link,
    Create
}

public static class ExternalSignIn
{
    public const int MaxNameLength = 100;
    public const string InvalidToken = "No se pudo validar la cuenta de Google. Intentá nuevamente.";
    public const string NotConfigured = "El ingreso con Google no está disponible en este momento.";
    public const string UnverifiedEmail = "El email de la cuenta de Google no está verificado.";
    public const string InactiveAccount = "La cuenta está desactivada.";
    public const string NotACustomer = "Ese email pertenece a una cuenta de empresa, que ingresa desde el panel o la app.";

    public static bool TryParseProvider(string? value, out ExternalProvider provider) =>
        Enum.TryParse(value, ignoreCase: true, out provider) && Enum.IsDefined(provider);

    public static ExternalSignInAction Resolve(ExternalIdentity identity, User? linkedUser, User? userByEmail)
    {
        if (linkedUser != null)
        {
            EnsureCanEnter(linkedUser);
            return ExternalSignInAction.SignIn;
        }

        if (!identity.EmailVerified)
            throw new InvalidOperationException(UnverifiedEmail);

        if (userByEmail == null)
            return ExternalSignInAction.Create;

        EnsureCanEnter(userByEmail);
        return ExternalSignInAction.Link;
    }

    public static string DisplayName(ExternalIdentity identity)
    {
        var name = string.IsNullOrWhiteSpace(identity.FullName)
            ? identity.Email.Split('@')[0]
            : identity.FullName.Trim();
        return name.Length > MaxNameLength ? name[..MaxNameLength] : name;
    }

    private static void EnsureCanEnter(User user)
    {
        if (user.RoleId != (int)RoleType.EmpleadoExterno)
            throw new InvalidOperationException(NotACustomer);
        if (!user.IsActive)
            throw new InvalidOperationException(InactiveAccount);
    }
}
