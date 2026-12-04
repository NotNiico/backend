namespace Application.Subscriptions;

using Domain.Entities;
using Domain.Enums;

public static class OrganizationSignup
{
    public const int ActivationHours = 72;
    public const string OrganizationType = "Empresa";
    public const string EventNote = "Registro desde la web";

    public static bool CanResendActivation(User user) =>
        !user.IsActive
        && user.HasPendingInvitation
        && user.RoleId == (int)RoleType.Administrador
        && user.OrganizationId is not null;
}
