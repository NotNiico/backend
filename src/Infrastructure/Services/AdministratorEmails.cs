namespace Infrastructure.Services;

using Application.Interfaces;
using Domain.Entities;
using Microsoft.Extensions.Logging;

public static class AdministratorEmails
{
    public static async Task SendToAllAsync(
        IUserRepository users, ILogger logger, int organizationId, string what, Func<User, Task> send)
    {
        IEnumerable<User> admins;
        try
        {
            admins = (await users.GetAllByOrganizationAsync(organizationId, null, "Administrador", "active", 1, 100)).Items;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo obtener los administradores de la organización {OrganizationId} para el email de {What}.",
                organizationId, what);
            return;
        }

        foreach (var admin in admins)
        {
            try
            {
                await send(admin);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "No se pudo enviar el email de {What} al administrador {AdminId}.", what, admin.Id);
            }
        }
    }
}
