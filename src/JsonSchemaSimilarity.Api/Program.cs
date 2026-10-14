using JsonSchemaSimilarity.Api.Endpoints;
using JsonSchemaSimilarity.Api.Infrastructure;
using JsonSchemaSimilarity.Core.Contracts;
using JsonSchemaSimilarity.Core.Fakes;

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

// Composition root: the fake implementations are selected here. They can be
// replaced by real research implementations without changing the endpoints.
builder.Services.AddSingleton<IFingerprinter, FakeFingerprinter>();
builder.Services.AddSingleton<ISimilarityComparer, FakeSimilarityComparer>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapSimilarityEndpoints();

app.Run();

public partial class Program
{
}
