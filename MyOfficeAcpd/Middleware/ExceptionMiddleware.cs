using System.Text.Json;
using Microsoft.AspNetCore.Http;
using MyOfficeAcpd.DTOs;
using MyOfficeAcpd.Infrastructure;

namespace MyOfficeAcpd.Middleware;

public sealed class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (BadHttpRequestException ex)
        {
            logger.LogWarning(ex, "Bad HTTP request for {Method} {Path}", context.Request.Method, context.Request.Path);
            await ApiErrorWriter.WriteAsync(context, StatusCodes.Status400BadRequest, "Request is invalid.", "bad_request");
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Invalid JSON for {Method} {Path}", context.Request.Method, context.Request.Path);
            await ApiErrorWriter.WriteAsync(context, StatusCodes.Status400BadRequest, "Request is invalid.", "bad_request");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            await ApiErrorWriter.WriteAsync(
                context,
                StatusCodes.Status500InternalServerError,
                "An unexpected error occurred.",
                "internal_error");
        }
    }
}