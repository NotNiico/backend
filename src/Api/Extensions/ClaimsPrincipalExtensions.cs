namespace Api.Extensions;

using System.Security.Claims;

/// <summary>
/// Lanzada cuando un endpoint org-scoped es invocado por un usuario sin organización
/// (EmpleadoExterno o SuperAdmin). El middleware la traduce a 403.
/// </summary>
public class MissingOrganizationException : Exception
{
    public MissingOrganizationException()
        : base("Tu cuenta no pertenece a ninguna organización, no tenés acceso a este recurso.") { }
}

public static class ClaimsPrincipalExtensions
{
    public static int GetOrganizationId(this ClaimsPrincipal user)
    {
        var claim = user.FindFirst("OrganizationId");
        if (claim == null || !int.TryParse(claim.Value, out var orgId))
            throw new MissingOrganizationException();

        return orgId;
    }
}
