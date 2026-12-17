using System.Text.Json;
using MyOfficeAcpd.DTOs;

namespace MyOfficeAcpd.Infrastructure;

internal static class ApiErrorWriter
{
    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    internal static Task WriteAsync(HttpContext context, int statusCode, string message, string code) =>
        WriteAsync(context, statusCode, new ErrorResponseDto { Message = message, Code = code });

    internal static async Task WriteAsync(HttpContext context, int statusCode, ErrorResponseDto body)
    {
        if (context.Response.HasStarted)
            return;

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(body, JsonOptions));
    }
}