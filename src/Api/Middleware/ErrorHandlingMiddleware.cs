namespace Api.Middleware;

using System.Text.Json;
using Microsoft.Extensions.Hosting;

public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger, IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception: {Method} {Path}", context.Request.Method, context.Request.Path);

            context.Response.StatusCode = 500;
            context.Response.ContentType = "application/json";

            var message = _env.IsDevelopment()
                ? ex.Message
                : "Ocurrió un error interno. Intentá de nuevo más tarde.";

            await context.Response.WriteAsync(
                JsonSerializer.Serialize(new { message }),
                context.RequestAborted);
        }
    }
}
