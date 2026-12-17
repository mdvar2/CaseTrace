using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CaseTrace.Tests.Api;

/// <summary>
/// openapi/v1.json is the contract the frontend client is generated from.
/// This test fails if the running API and the committed file disagree.
/// Run with UPDATE_OPENAPI=1 to rewrite the file, then commit it.
/// </summary>
[Collection(ApiHostCollection.Name)]
public class OpenApiContractTests
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    [Fact]
    public async Task Committed_openapi_matches_the_running_api()
    {
        // The API needs a connection string to start, but this test never touches the database.
        Environment.SetEnvironmentVariable(
            "ConnectionStrings__CaseTraceDb", "Host=localhost;Database=unused;Username=unused;Password=unused");

        Environment.SetEnvironmentVariable("Jwt__SigningKey", ApiHostCollection.TestSigningKey);

        await using var baseFactory = new WebApplicationFactory<Program>();
        var factory = baseFactory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using var client = factory.CreateClient();

        var live = Normalise(await client.GetStringAsync("/openapi/v1.json"));
        var path = Path.Combine(RepoRoot(), "openapi", "v1.json");

        if (Environment.GetEnvironmentVariable("UPDATE_OPENAPI") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, live);
        }

        Assert.True(File.Exists(path),
            "openapi/v1.json is missing. Run the tests with UPDATE_OPENAPI=1 to create it.");
        var committed = Normalise(await File.ReadAllTextAsync(path));
        Assert.True(committed == live,
            "openapi/v1.json is out of date. Run the tests with UPDATE_OPENAPI=1 and commit the file.");
    }

    private static string Normalise(string json) =>
        JsonNode.Parse(json)!.ToJsonString(Indented).Replace("\r\n", "\n") + "\n";

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "global.json")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repo root (global.json) not found.");
    }
}