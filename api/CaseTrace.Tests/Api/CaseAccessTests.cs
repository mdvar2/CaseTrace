using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CaseTrace.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace CaseTrace.Tests.Api;

/// <summary>
/// Proof that a case is private to its members. Runs the real API against a throwaway PostgreSQL
/// (Testcontainers), so it needs Docker.
/// </summary>
[Collection(ApiHostCollection.Name)]
public sealed class CaseAccessTests : IAsyncLifetime
{
#pragma warning disable CS0618 // Builder signature differs between Testcontainers versions; WithImage works in both.
    private readonly PostgreSqlContainer database = new PostgreSqlBuilder().WithImage("postgres:17").Build();
#pragma warning restore CS0618
    private WebApplicationFactory<Program> factory = null!;

    public async Task InitializeAsync()
    {
        await database.StartAsync();
        Environment.SetEnvironmentVariable("ConnectionStrings__CaseTraceDb", database.GetConnectionString());
        Environment.SetEnvironmentVariable("Jwt__SigningKey", ApiHostCollection.TestSigningKey);

        factory = new WebApplicationFactory<Program>();
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<CaseTraceDbContext>().Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await factory.DisposeAsync();
        await database.DisposeAsync();
    }

    [Fact]
    public async Task Another_users_case_is_404_on_every_endpoint()
    {
        var alice = await SignedInClient("alice@example.test");
        var bob = await SignedInClient("bob@example.test");

        // Alice builds a small case.
        var caseId = await IdOf(await alice.PostAsJsonAsync("/api/v1/cases", new { title = "Alice's case" }));
        var root = $"/api/v1/cases/{caseId}";
        var suspectId = await IdOf(await alice.PostAsJsonAsync($"{root}/suspects", new { name = "Thabo" }));
        var locationId = await IdOf(await alice.PostAsJsonAsync($"{root}/locations", new { name = "Garage" }));
        var evidenceId = await IdOf(await alice.PostAsJsonAsync($"{root}/evidence", new { kind = "Cctv", label = "CCTV" }));
        var placement = new
        {
            suspectId, locationId, source = "SuspectStatement",
            start = "2026-12-05T20:00:00+02:00", end = "2026-12-05T21:00:00+02:00",
        };
        var placementId = await IdOf(await alice.PostAsJsonAsync($"{root}/placements", placement));

        // Bob tries every endpoint with Alice's ids. Every answer must be 404.
        var attempts = new (string Name, Func<Task<HttpResponseMessage>> Call)[]
        {
            ("GET case", () => bob.GetAsync(root)),
            ("GET analysis", () => bob.GetAsync($"{root}/analysis")),
            ("POST suspect", () => bob.PostAsJsonAsync($"{root}/suspects", new { name = "X" })),
            ("POST location", () => bob.PostAsJsonAsync($"{root}/locations", new { name = "X" })),
            ("POST evidence", () => bob.PostAsJsonAsync($"{root}/evidence", new { kind = "Cctv", label = "X" })),
            ("POST link", () => bob.PostAsJsonAsync($"{root}/evidence/{evidenceId}/links", new { suspectId, type = "Implicates" })),
            ("POST withdraw evidence", () => bob.PostAsync($"{root}/evidence/{evidenceId}/withdraw", null)),
            ("POST placement", () => bob.PostAsJsonAsync($"{root}/placements", placement)),
            ("POST withdraw placement", () => bob.PostAsync($"{root}/placements/{placementId}/withdraw", null)),
            ("PUT location", () => bob.PutAsJsonAsync($"{root}/locations/{locationId}", new { name = "X" })),
            ("PUT suspect", () => bob.PutAsJsonAsync($"{root}/suspects/{suspectId}", new { name = "X" })),
            ("DELETE case", () => bob.DeleteAsync(root)),
        };

        foreach (var (name, call) in attempts)
        {
            var response = await call();
            Assert.True(response.StatusCode == HttpStatusCode.NotFound,
                $"{name} returned {(int)response.StatusCode}, expected 404.");
        }

        // Bob's case list does not show Alice's case, and nothing Bob tried changed it.
        var bobsCases = await bob.GetFromJsonAsync<JsonElement>("/api/v1/cases");
        Assert.Equal(0, bobsCases.GetArrayLength());
        var aliceView = await alice.GetFromJsonAsync<JsonElement>(root);
        Assert.Equal("Thabo", aliceView.GetProperty("suspects")[0].GetProperty("name").GetString());
    }

    [Fact]
    public async Task Requests_without_a_token_get_401()
    {
        var anonymous = factory.CreateClient();

        var response = await anonymous.GetAsync("/api/v1/cases");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Wrong_password_and_unknown_email_get_the_same_answer()
    {
        await SignedInClient("alice@example.test");
        var client = factory.CreateClient();

        var wrongPassword = await client.PostAsJsonAsync("/api/v1/auth/login",
            new { email = "alice@example.test", password = "not-the-password" });
        var unknownEmail = await client.PostAsJsonAsync("/api/v1/auth/login",
            new { email = "nobody@example.test", password = "not-the-password" });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal(await Title(wrongPassword), await Title(unknownEmail));
    }

    private async Task<HttpClient> SignedInClient(string email)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/auth/register",
            new { email, password = "correct-horse-battery" });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return client;
    }

    private static async Task<Guid> IdOf(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("id").GetGuid();
    }

    private static async Task<string?> Title(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString();
}