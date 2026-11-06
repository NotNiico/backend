namespace Api.Filters;

using Api.Extensions;
using Application.Interfaces;
using Application.Subscriptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

[AttributeUsage(AttributeTargets.Method)]
public class RequireActiveSubscriptionAttribute : Attribute, IAsyncActionFilter
{
    public bool ForReservations { get; set; }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var subscriptions = context.HttpContext.RequestServices.GetRequiredService<ISubscriptionService>();
        var access = await subscriptions.GetAccessAsync(context.HttpContext.User.GetOrganizationId());

        if (!access.CanWrite)
        {
            context.Result = new ObjectResult(new
            {
                message = ForReservations ? SubscriptionAccess.SuspendedReservationMessage : SubscriptionAccess.SuspendedMessage,
                code = SubscriptionAccess.SuspendedCode
            })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
            return;
        }

        await next();
    }
}
