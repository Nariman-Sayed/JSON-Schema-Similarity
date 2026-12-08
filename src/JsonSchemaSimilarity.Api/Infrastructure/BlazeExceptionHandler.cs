using JsonSchemaSimilarity.Blaze;
using Microsoft.AspNetCore.Diagnostics;

namespace JsonSchemaSimilarity.Api.Infrastructure;

/// <summary>
/// Maps the typed failures of the Blaze canonicalize wrapper to HTTP status
/// codes with a consistent ProblemDetails body.
/// </summary>
/// <remarks>
/// Client-caused failures use 400 or 422. Failures of the external tool or its
/// configuration use 502, 503, or 504. The global ProblemDetails customization
/// replaces the detail of every 5xx response with a generic message, so the
/// tool's standard error and internal paths are not exposed to clients.
/// </remarks>
internal sealed class BlazeExceptionHandler(IProblemDetailsService problemDetailsService)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        (int statusCode, string title, string detail)? mapping = exception switch
        {
            InvalidSchemaException invalid => (
                StatusCodes.Status400BadRequest,
                "Invalid schema",
                invalid.Message),
            UnsupportedDraftException unsupported => (
                StatusCodes.Status422UnprocessableEntity,
                "Unsupported schema draft",
                unsupported.Message),
            BlazeNotFoundException notFound => (
                StatusCodes.Status503ServiceUnavailable,
                "Blaze canonicalizer unavailable",
                notFound.Message),
            BlazeTimeoutException timeout => (
                StatusCodes.Status504GatewayTimeout,
                "Blaze canonicalizer timed out",
                timeout.Message),
            BlazeFailedException failed => (
                StatusCodes.Status502BadGateway,
                "Blaze canonicalizer failed",
                failed.Message),
            _ => null,
        };

        if (mapping is not { } value)
        {
            return false;
        }

        httpContext.Response.StatusCode = value.statusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails =
            {
                Title = value.title,
                Detail = value.detail,
                Status = value.statusCode,
            },
        });
    }
}
