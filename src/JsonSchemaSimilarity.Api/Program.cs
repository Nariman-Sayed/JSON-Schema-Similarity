using JsonSchemaSimilarity.Api.Endpoints;
using JsonSchemaSimilarity.Api.Infrastructure;
using JsonSchemaSimilarity.Blaze;
using JsonSchemaSimilarity.Core.Algorithms;
using JsonSchemaSimilarity.Core.Contracts;
using JsonSchemaSimilarity.Core.Fakes;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

// A schema is carried as raw text in a request body. One megabyte comfortably
// exceeds realistic JSON Schema sizes while bounding memory per request.
const long MaxRequestBodyBytes = 1 * 1024 * 1024;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = MaxRequestBodyBytes);

builder.Services.AddProblemDetails(options =>
{
    // Never expose internal exception details to clients, in any environment.
    options.CustomizeProblemDetails = context =>
    {
        if (context.ProblemDetails.Status is >= StatusCodes.Status500InternalServerError)
        {
            context.ProblemDetails.Detail = "An unexpected error occurred while processing the request.";
            context.ProblemDetails.Extensions.Remove("exception");
        }
    };
});
builder.Services.AddExceptionHandler<BadHttpRequestExceptionHandler>();
builder.Services.AddExceptionHandler<BlazeExceptionHandler>();

builder.Services.AddHealthChecks();

builder.Services.Configure<FingerprintStoreOptions>(
    builder.Configuration.GetSection(FingerprintStoreOptions.SectionName));
builder.Services.AddSingleton<IFingerprintStore>(sp =>
    new InMemoryFingerprintStore(
        sp.GetRequiredService<IOptions<FingerprintStoreOptions>>().Value));

// Blaze is an optional external tool. With no configured executable path the
// canonicalize endpoint returns 503 and the fingerprint and compare endpoints
// are unaffected.
builder.Services.Configure<BlazeCanonicalizerOptions>(
    builder.Configuration.GetSection(BlazeConfigurationSection.Name));
builder.Services.AddSingleton<IBlazeCanonicalizer>(sp =>
    new BlazeCanonicalizer(
        new ProcessRunner(),
        sp.GetRequiredService<IOptions<BlazeCanonicalizerOptions>>().Value));

// Composition root: the fake implementations are selected here. They can be
// replaced by real research implementations without changing the endpoints.
builder.Services.AddSingleton<IFingerprinter, FakeFingerprinter>();
builder.Services.AddSingleton<ISimilarityComparer, FakeSimilarityComparer>();

// Algorithm selection: the registry's default algorithm is backed by the
// IFingerprinter and ISimilarityComparer resolved from DI, so test overrides
// of those contracts still flow into the default algorithm.
builder.Services.AddSingleton<AlgorithmRegistry>(sp =>
{
    var registry = new AlgorithmRegistry(
        sp.GetRequiredService<IFingerprinter>(),
        sp.GetRequiredService<ISimilarityComparer>());

    registry.Register("minhash", new MinHashFingerprinter(), new MinHashSimilarityComparer());
    registry.Register("compact", new CompactFingerprinter(), new CompactSimilarityComparer());

    registry.Freeze();
    return registry;
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapHealthChecks("/health")
    .WithMetadata(new HttpMethodMetadata(new[] { HttpMethods.Get }));
app.MapSimilarityEndpoints();
app.MapBlazeEndpoints();
app.MapFingerprintStoreEndpoints();

app.Run();

public partial class Program
{
}

internal static class BlazeConfigurationSection
{
    public const string Name = "Blaze";
}
