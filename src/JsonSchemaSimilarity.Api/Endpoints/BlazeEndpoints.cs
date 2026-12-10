using JsonSchemaSimilarity.Api.Contracts;
using JsonSchemaSimilarity.Blaze;

namespace JsonSchemaSimilarity.Api.Endpoints;

/// <summary>
/// Maps the HTTP endpoint that exposes the Blaze canonicalize wrapper.
/// </summary>
/// <remarks>
/// The endpoint runs an external process. It is a wrapper surface, not a
/// similarity operation, and it does not select an algorithm. Failures are
/// mapped to ProblemDetails by <c>BlazeExceptionHandler</c>.
/// </remarks>
internal static class BlazeEndpoints
{
    public static IEndpointRouteBuilder MapBlazeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/similarity/canonicalize", Canonicalize);

        return endpoints;
    }

    private static IResult Canonicalize(
        CanonicalizeSchemaRequest request,
        IBlazeCanonicalizer canonicalizer)
    {
        if (string.IsNullOrWhiteSpace(request.Schema))
        {
            return Results.Problem(
                title: "Missing schema",
                detail: "A non-empty 'schema' field is required.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        BlazeCanonicalizationResult result = canonicalizer.Canonicalize(request.Schema);

        return Results.Ok(new CanonicalizeSchemaResponse(
            result.CanonicalJson,
            result.DetectedSchema,
            result.BlazeCommit));
    }
}
