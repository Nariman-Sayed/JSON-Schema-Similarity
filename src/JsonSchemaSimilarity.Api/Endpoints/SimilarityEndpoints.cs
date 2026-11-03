using System.Diagnostics;
using System.Text;
using JsonSchemaSimilarity.Api.Contracts;
using JsonSchemaSimilarity.Api.Infrastructure;
using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Api.Endpoints;

/// <summary>
/// Maps the HTTP endpoints that expose the fingerprinting and similarity
/// operations. The endpoints contain orchestration only: they validate the HTTP
/// request boundary, construct Core input objects, and translate Core results
/// into HTTP responses. Algorithm logic stays in the Core implementations.
/// </summary>
internal static class SimilarityEndpoints
{
    public static IEndpointRouteBuilder MapSimilarityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/similarity/algorithms", ListAlgorithms);
        endpoints.MapPost("/api/similarity/fingerprint", Fingerprint);
        endpoints.MapPost("/api/similarity/compare", Compare);

        return endpoints;
    }

    private static IResult ListAlgorithms(AlgorithmRegistry registry) =>
        Results.Ok(new ListAlgorithmsResponse(
            AlgorithmRegistry.DefaultName,
            SortedNames(registry.Names)));

    // A dictionary does not guarantee enumeration order, so sort explicitly to
    // keep both the listing response and the unknown-algorithm detail stable.
    private static IReadOnlyList<string> SortedNames(IReadOnlyCollection<string> names) =>
        names.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToArray();

    private static IResult Fingerprint(FingerprintSchemaRequest request, AlgorithmRegistry registry)
    {
        if (string.IsNullOrWhiteSpace(request.Schema))
        {
            return InvalidRequest(
                "Missing schema",
                "A non-empty 'schema' field is required.");
        }

        if (!registry.TryResolve(request.Algorithm, out IFingerprinter fingerprinter, out _))
        {
            return UnknownAlgorithm(request.Algorithm, registry.Names);
        }

        bool includeMetrics = request.IncludeMetrics is true;
        (FingerprintResult result, double? fingerprintMilliseconds) =
            RunFingerprint(fingerprinter, new JsonSchemaDocument(request.Schema), includeMetrics);

        if (!result.IsSuccess)
        {
            return FromSchemaInputError(result.Error!.Value);
        }

        string representation = result.Fingerprint!.Representation;
        FingerprintMetrics? metrics = includeMetrics
            ? new FingerprintMetrics(
                Encoding.UTF8.GetByteCount(representation),
                fingerprintMilliseconds!.Value)
            : null;

        return Results.Ok(new FingerprintSchemaResponse(representation, metrics));
    }

    private static IResult Compare(
        CompareSchemasRequest request,
        AlgorithmRegistry registry)
    {
        if (string.IsNullOrWhiteSpace(request.LeftSchema) || string.IsNullOrWhiteSpace(request.RightSchema))
        {
            return InvalidRequest(
                "Missing schema",
                "Both 'leftSchema' and 'rightSchema' are required and must be non-empty.");
        }

        if (!registry.TryResolve(request.Algorithm, out IFingerprinter fingerprinter, out ISimilarityComparer comparer))
        {
            return UnknownAlgorithm(request.Algorithm, registry.Names);
        }

        bool includeMetrics = request.IncludeMetrics is true;

        (FingerprintResult left, double? leftMilliseconds) =
            RunFingerprint(fingerprinter, new JsonSchemaDocument(request.LeftSchema), includeMetrics);
        if (!left.IsSuccess)
        {
            return FromSchemaInputError(left.Error!.Value);
        }

        (FingerprintResult right, double? rightMilliseconds) =
            RunFingerprint(fingerprinter, new JsonSchemaDocument(request.RightSchema), includeMetrics);
        if (!right.IsSuccess)
        {
            return FromSchemaInputError(right.Error!.Value);
        }

        long compareStart = includeMetrics ? Stopwatch.GetTimestamp() : 0;
        SimilarityResult result = comparer.Compare(left.Fingerprint!, right.Fingerprint!);
        double? compareMilliseconds = includeMetrics
            ? Stopwatch.GetElapsedTime(compareStart).TotalMilliseconds
            : null;

        if (!result.IsSuccess)
        {
            return FromSimilarityError(result.Error!.Value);
        }

        string leftRepresentation = left.Fingerprint!.Representation;
        string rightRepresentation = right.Fingerprint!.Representation;
        CompareMetrics? metrics = includeMetrics
            ? new CompareMetrics(
                Encoding.UTF8.GetByteCount(leftRepresentation),
                Encoding.UTF8.GetByteCount(rightRepresentation),
                leftMilliseconds!.Value + rightMilliseconds!.Value,
                compareMilliseconds!.Value)
            : null;

        return Results.Ok(new CompareSchemasResponse(result.Score!.Value, metrics));
    }

    private static (FingerprintResult Result, double? ElapsedMilliseconds) RunFingerprint(
        IFingerprinter fingerprinter,
        JsonSchemaDocument document,
        bool measure)
    {
        long start = measure ? Stopwatch.GetTimestamp() : 0;
        FingerprintResult result = fingerprinter.Fingerprint(document);
        double? elapsedMilliseconds = measure
            ? Stopwatch.GetElapsedTime(start).TotalMilliseconds
            : null;

        return (result, elapsedMilliseconds);
    }

    private static IResult UnknownAlgorithm(string? name, IReadOnlyCollection<string> names) =>
        Results.Problem(
            title: "Unknown algorithm",
            detail: $"Unknown algorithm '{name}'. Available algorithms: {string.Join(", ", SortedNames(names))}.",
            statusCode: StatusCodes.Status400BadRequest);

    private static IResult InvalidRequest(string title, string detail) =>
        Results.Problem(title: title, detail: detail, statusCode: StatusCodes.Status400BadRequest);

    private static IResult FromSchemaInputError(SchemaInputError error) => error switch
    {
        SchemaInputError.EmptyInput => InvalidRequest(
            "Invalid schema input",
            "The schema must be non-empty text."),
        _ => InvalidRequest(
            "Invalid schema input",
            "The schema input could not be processed."),
    };

    private static IResult FromSimilarityError(SimilarityError error) => error switch
    {
        SimilarityError.IncompatibleFingerprints => Results.Problem(
            title: "Incomparable fingerprints",
            detail: "The two schema fingerprints cannot be compared by the configured comparer.",
            statusCode: StatusCodes.Status422UnprocessableEntity),
        _ => Results.Problem(
            title: "Similarity comparison failed",
            detail: "The similarity comparison could not be completed.",
            statusCode: StatusCodes.Status422UnprocessableEntity),
    };
}
