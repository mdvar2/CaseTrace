namespace CaseTrace.Tests.Api;

/// <summary>
/// Tests that start the API set process-wide environment variables (connection string, signing key).
/// Putting them in one collection makes xUnit run them one after another, so they never clash.
/// </summary>
[CollectionDefinition(Name)]
public sealed class ApiHostCollection
{
    public const string Name = "API host";
    public const string TestSigningKey = "test-only-signing-key-not-a-secret-0123456789";
}