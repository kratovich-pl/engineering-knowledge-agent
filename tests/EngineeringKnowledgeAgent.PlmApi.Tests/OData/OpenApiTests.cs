using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EngineeringKnowledgeAgent.PlmApi.Tests.OData;

/// <summary>The OpenAPI document is generated from the EDM model; no database needed.</summary>
public sealed class OpenApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task OpenApi_AdvertisesExactlyTheImplementedOperations()
    {
        using var client = factory.CreateClient();

        var document = await client.GetJsonAsync("/openapi/v1.json");

        var operations = document.GetProperty("paths").EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject()
                .Where(op => op.Name is "get" or "post" or "put" or "patch" or "delete")
                .Select(op => $"{op.Name.ToUpperInvariant()} {path.Name}"))
            .Order()
            .ToList();

        Assert.Equal(
            [
                "GET /BomLines",
                "GET /BomLines({Id})",
                "GET /ChangeRequests",
                "GET /ChangeRequests({Id})",
                "GET /Documents",
                "GET /Documents({Id})",
                "GET /Parts",
                "GET /Parts({Id})",
                "GET /Parts({Id})/Plm.WhereUsed()",
                "POST /ChangeRequests",
            ],
            operations);
        Assert.EndsWith("/odata", document.GetProperty("servers")[0].GetProperty("url").GetString(), StringComparison.Ordinal);
        Assert.Equal(JsonValueKind.Object, document.GetProperty("components").GetProperty("schemas").GetProperty("Plm.WhereUsedEntry").ValueKind);
    }
}
