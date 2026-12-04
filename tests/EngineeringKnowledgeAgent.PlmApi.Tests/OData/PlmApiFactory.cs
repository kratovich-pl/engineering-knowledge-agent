using System.Net.Http.Json;
using System.Text.Json;
using EngineeringKnowledgeAgent.PlmApi.Data;
using EngineeringKnowledgeAgent.PlmApi.Data.Seed;
using EngineeringKnowledgeAgent.PlmApi.Tests.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace EngineeringKnowledgeAgent.PlmApi.Tests.OData;

/// <summary>The API running against its own migrated and seeded SQL Server database.</summary>
public sealed class PlmApiFactory(SqlServerFixture sql) : WebApplicationFactory<Program>, IAsyncLifetime
{
    private string? _connectionString;

    public async ValueTask InitializeAsync()
    {
        await using var db = await sql.CreateMigratedContextAsync(TestContext.Current.CancellationToken);
        await PlmSeeder.SeedAsync(db, TestContext.Current.CancellationToken);
        _connectionString = db.Database.GetConnectionString();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:Plm", _connectionString);

    /// <summary>Direct access to the API's database, for arranging and checking test data.</summary>
    public PlmDbContext CreateDbContext() => SqlServerFixture.CreateContext(_connectionString!);
}

/// <summary>Helpers for reading OData JSON payloads.</summary>
internal static class ODataJson
{
    public static async Task<JsonElement> GetJsonAsync(this HttpClient client, string url)
    {
        using var response = await client.GetAsync(new Uri(url, UriKind.Relative), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.IsSuccessStatusCode, $"GET {url} returned {(int)response.StatusCode}: {body}");
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    public static async Task<HttpResponseMessage> PostJsonAsync(this HttpClient client, string url, object body) =>
        await client.PostAsJsonAsync(new Uri(url, UriKind.Relative), body, TestContext.Current.CancellationToken);

    public static JsonElement[] Values(this JsonElement payload) => [.. payload.GetProperty("value").EnumerateArray()];
}
