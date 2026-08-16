using System.Net;
using System.Text.Json;
using EventBookingPlatform.Api.Common;
using Microsoft.EntityFrameworkCore;

namespace EventBookingPlatform.Api.Common.Middleware;

// Central place that turns exceptions into consistent JSON error responses,
// so controllers/services can just "throw" instead of building ActionResults
// for every failure path.
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var (statusCode, message) = MapException(ex);

            if (statusCode == HttpStatusCode.InternalServerError)
                _logger.LogError(ex, "Unhandled exception");
            else
                _logger.LogWarning(ex, "Handled exception mapped to {StatusCode}", statusCode);

            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)statusCode;

            var payload = JsonSerializer.Serialize(new
            {
                status = (int)statusCode,
                error = statusCode.ToString(),
                message
            });

            await context.Response.WriteAsync(payload);
        }
    }

    private static (HttpStatusCode, string) MapException(Exception ex) => ex switch
    {
        NotFoundException => (HttpStatusCode.NotFound, ex.Message),
        ForbiddenException => (HttpStatusCode.Forbidden, ex.Message),
        ValidationAppException => (HttpStatusCode.BadRequest, ex.Message),
        ConflictException => (HttpStatusCode.Conflict, ex.Message),

        // Belt-and-braces: if a DbUpdateConcurrencyException ever escapes a
        // service without being translated to ConflictException, still return
        // 409 instead of leaking a 500.
        DbUpdateConcurrencyException => (HttpStatusCode.Conflict,
            "This seat was modified by another request. Please retry."),

        _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred.")
    };
}
