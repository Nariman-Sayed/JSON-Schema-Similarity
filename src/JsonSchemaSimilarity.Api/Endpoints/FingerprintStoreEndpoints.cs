using System.Text;
using JsonSchemaSimilarity.Api.Contracts;
using JsonSchemaSimilarity.Api.Infrastructure;
using JsonSchemaSimilarity.Core.Contracts;
using Microsoft.Extensions.Options;

namespace JsonSchemaSimilarity.Api.Endpoints;

/// <summary>
/// Maps the endpoints for stored fingerprints. The endpoints contain
/// orchestration only: they validate the HTTP boundary, use the algorithm
/// registry and the store, and translate results into HTTP responses.
/// </summary>
internal static class FingerprintStoreEndpoints
{
    public static IEndpointRouteBuilder MapFingerprintStoreEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/similarity/fingerprints", Store);
        endpoints.MapGet("/api/similarity/fingerprints/{id:guid}", Get);
        endpoints.MapDelete("/api/similarity/fingerprints/{id:guid}", Delete);
        endpoints.MapPost("/api/similarity/fingerprints/compare", CompareStored);

        return endpoints;
    }

    private static IResult Store(
        FingerprintSchemaRequest request,
        AlgorithmRegistry registry,
        IFingerprintStore store,
        IOptions<FingerprintStoreOptions> options)
    {
        if (string.IsNullOrWhiteSpace(request.Schema))
        {
            return InvalidRequest("Missing schema", "A non-empty 'schema' field is required.");
        }

        if (!registry.TryResolve(request.Algorithm, out IFingerprinter fingerprinter, out _))
        {
            return UnknownAlgorithm(request.Algorithm, registry.Names);
        }

        FingerprintResult result = fingerprinter.Fingerprint(new JsonSchemaDocument(request.Schema));
        if (!result.IsSuccess)
        {
            return FromSchemaInputError(result.Error!.Value);
        }

        string algorithm = string.IsNullOrWhiteSpace(request.Algorithm)
            ? AlgorithmRegistry.DefaultName
            : request.Algorithm;

        long sizeBytes = Encoding.UTF8.GetByteCount(result.Fingerprint!.Representation);

        FingerprintStoreAddResult addResult = store.TryAdd(
            result.Fingerprint,
            algorithm,
            sizeBytes,
            out FingerprintEntry? entry);

        return addResult switch
        {
            FingerprintStoreAddResult.Added => Results.Created(
                $"/api/similarity/fingerprints/{entry!.Id}",
                ToResponse(entry)),
            FingerprintStoreAddResult.EntryTooLarge => Results.Problem(
                title: "Fingerprint too large",
                detail:
                    $"The fingerprint representation is {sizeBytes} bytes, which exceeds the " +
                    $"MaxEntryBytes limit of {options.Value.MaxEntryBytes} bytes.",
                statusCode: StatusCodes.Status413PayloadTooLarge),
            FingerprintStoreAddResult.Full => Results.Problem(
                title: "Fingerprint store is full",
                detail:
                    "The fingerprint store reached its entry or total size limit. " +
                    "Delete stored fingerprints to free capacity.",
                statusCode: StatusCodes.Status503ServiceUnavailable),
            _ => throw new InvalidOperationException(
                $"Unexpected fingerprint store result '{addResult}'.")
        };
    }

    private static IResult Get(Guid id, IFingerprintStore store)
    {
        if (!store.TryGet(id, out FingerprintEntry? entry))
        {
            return NotFound(id);
        }

        return Results.Ok(ToResponse(entry!));
    }

    private static IResult Delete(Guid id, IFingerprintStore store) =>
        store.Remove(id) ? Results.NoContent() : NotFound(id);

    private static IResult CompareStored(
        CompareStoredFingerprintsRequest request,
        AlgorithmRegistry registry,
        IFingerprintStore store)
    {
        if (request.LeftId == Guid.Empty || request.RightId == Guid.Empty)
        {
            return InvalidRequest(
                "Missing fingerprint id",
                "Both 'leftId' and 'rightId' are required.");
        }

        if (!store.TryGet(request.LeftId, out FingerprintEntry? left))
        {
            return NotFound(request.LeftId);
        }

        if (!store.TryGet(request.RightId, out FingerprintEntry? right))
        {
            return NotFound(request.RightId);
        }

        if (!string.Equals(left!.Algorithm, right!.Algorithm, StringComparison.OrdinalIgnoreCase))
        {
            return Results.Problem(
                title: "Incompatible fingerprints",
                detail:
                    $"Fingerprint '{left.Id}' was created with algorithm '{left.Algorithm}' and " +
                    $"fingerprint '{right.Id}' with algorithm '{right.Algorithm}'. Stored " +
                    "fingerprints can only be compared when both were created by the same algorithm.",
                statusCode: StatusCodes.Status422UnprocessableEntity);
        }

        if (!registry.TryResolve(left.Algorithm, out _, out ISimilarityComparer comparer))
        {
            return Results.Problem(
                title: "Incomparable fingerprints",
                detail:
                    $"The stored algorithm '{left.Algorithm}' is not registered, so the stored " +
                    "fingerprints cannot be compared.",
                statusCode: StatusCodes.Status422UnprocessableEntity);
        }

        SimilarityResult result = comparer.Compare(left.Fingerprint, right.Fingerprint);
        if (!result.IsSuccess)
        {
            return FromSimilarityError(result.Error!.Value);
        }

        return Results.Ok(new CompareStoredFingerprintsResponse(result.Score!.Value, left.Algorithm));
    }

    private static StoredFingerprintResponse ToResponse(FingerprintEntry entry) =>
        new(
            entry.Id,
            entry.Algorithm,
            entry.Fingerprint.Representation,
            entry.CreatedUtc);

    private static IResult NotFound(Guid id) =>
        Results.Problem(
            title: "Fingerprint not found",
            detail: $"No stored fingerprint with id '{id}' was found.",
            statusCode: StatusCodes.Status404NotFound);

    private static IResult UnknownAlgorithm(string? name, IReadOnlyCollection<string> names) =>
        Results.Problem(
            title: "Unknown algorithm",
            detail:
                $"Unknown algorithm '{name}'. Available algorithms: " +
                $"{string.Join(", ", names.OrderBy(name => name, StringComparer.OrdinalIgnoreCase))}.",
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
            detail: "The two stored fingerprints cannot be compared by the configured comparer.",
            statusCode: StatusCodes.Status422UnprocessableEntity),
        _ => Results.Problem(
            title: "Similarity comparison failed",
            detail: "The similarity comparison could not be completed.",
            statusCode: StatusCodes.Status422UnprocessableEntity),
    };
}
