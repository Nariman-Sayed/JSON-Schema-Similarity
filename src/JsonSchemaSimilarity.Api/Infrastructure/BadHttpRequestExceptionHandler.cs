using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace JsonSchemaSimilarity.Api.Infrastructure;

/// <summary>
/// Maps exceptions that the framework raises for a malformed request, reported
/// as <see cref="BadHttpRequestException"/>, to their client-error status code
/// with a consistent ProblemDetails body. This covers malformed HTTP JSON in the
/// request body. A request body that exceeds Kestrel's per-request size limit is
/// rejected by the server itself before this handler runs, so it is handled by
/// the framework's default Problem Details, not here. Other exceptions are left
/// to the framework's default handling and are not converted into misleading
/// client errors.
/// </summary>
internal sealed class BadHttpRequestExceptionHandler(IProblemDetailsService problemDetailsService)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not BadHttpRequestException badRequest)
        {
            return false;
        }

        int statusCode = badRequest.StatusCode;
        httpContext.Response.StatusCode = statusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails =
            {
                Title = "Invalid request",
                Detail = statusCode == StatusCodes.Status413PayloadTooLarge
                    ? "The request body exceeds the allowed size."
                    : "The request body is missing or is not valid JSON.",
                Status = statusCode,
            },
        });
    }
}
