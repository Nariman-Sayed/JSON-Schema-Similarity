Status: Proposal - not decided

# Blaze Integration Options

This document records options for getting Blaze output into the .NET API. It
makes no benchmark or similarity-quality claim.

## What is implemented
- Pinned submodule: `third_party/blaze` (`.gitmodules`, url https://github.com/sourcemeta/blaze.git), recorded commit `4ae44feca874fa8476f52fbbbb07dd787bf17d9f` (`git submodule status`).
- Wrapper classes in `src/JsonSchemaSimilarity.Blaze/`: `BlazeCanonicalizer.cs`, `BlazeCanonicalizerOptions.cs`, `BlazeCanonicalizationResult.cs`, `IBlazeCanonicalizer.cs`, `IProcessRunner.cs`, `ProcessRunner.cs`, `CanonicalizingFingerprinter.cs`.
- Options in `src/JsonSchemaSimilarity.Blaze/BlazeCanonicalizerOptions.cs`: `ExecutablePath`, `Arguments`, `InputPlaceholder`, `Timeout`, `SupportedDrafts`, `BlazeCommit`.
- Typed exceptions in `src/JsonSchemaSimilarity.Blaze/`: `BlazeException`, `InvalidSchemaException`, `UnsupportedDraftException`, `BlazeNotFoundException`, `BlazeFailedException`, `BlazeTimeoutException`.
- Blaze exception to HTTP status mapping exists in `src/JsonSchemaSimilarity.Api/Infrastructure/BlazeExceptionHandler.cs` and is registered in `src/JsonSchemaSimilarity.Api/Program.cs`; no canonicalize HTTP endpoint exists in `src` (`git grep` for `MapBlazeEndpoints` and `/api/similarity/canonicalize` returned no matches).
