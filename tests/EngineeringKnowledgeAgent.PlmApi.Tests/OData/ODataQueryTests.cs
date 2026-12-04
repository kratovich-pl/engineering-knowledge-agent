using System.Net;
using System.Text.Json;

namespace EngineeringKnowledgeAgent.PlmApi.Tests.OData;

/// <summary>Read endpoints against the seeded synthetic catalog.</summary>
public sealed class ODataQueryTests(PlmApiFactory api) : IClassFixture<PlmApiFactory>
{
    private const string LevellingFoot = "Levelling foot M16 Ø80";

    private readonly HttpClient _client = api.CreateClient();

    [Fact]
    public async Task Metadata_DescribesEntitySetsAndWhereUsed()
    {
        using var response = await _client.GetAsync(new Uri("/odata/$metadata", UriKind.Relative), TestContext.Current.CancellationToken);
        var metadata = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("<EntitySet Name=\"Parts\"", metadata, StringComparison.Ordinal);
        Assert.Contains("<EntitySet Name=\"BomLines\"", metadata, StringComparison.Ordinal);
        Assert.Contains("<EntitySet Name=\"ChangeRequests\"", metadata, StringComparison.Ordinal);
        Assert.Contains("<Function Name=\"WhereUsed\" IsBound=\"true\"", metadata, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Parts_FilterAndSelect()
    {
        var payload = await _client.GetJsonAsync($"/odata/Parts?$filter=Name eq '{Uri.EscapeDataString(LevellingFoot)}'&$select=Number,Name,State");

        var part = Assert.Single(payload.Values());
        Assert.Equal(LevellingFoot, part.GetProperty("Name").GetString());
        Assert.Equal("Released", part.GetProperty("State").GetString());
        Assert.False(part.TryGetProperty("Description", out _), "$select must drop unselected properties.");
    }

    [Fact]
    public async Task Parts_FilterOnEnum_AcceptsPlainString()
    {
        var payload = await _client.GetJsonAsync("/odata/Parts?$filter=State eq 'obsolete' and Type eq 'Manufactured'&$select=State,Type");

        Assert.NotEmpty(payload.Values());
        Assert.All(payload.Values(), p =>
        {
            Assert.Equal("Obsolete", p.GetProperty("State").GetString());
            Assert.Equal("Manufactured", p.GetProperty("Type").GetString());
        });
    }

    [Fact]
    public async Task Parts_AreServedInPages_WithCount()
    {
        var payload = await _client.GetJsonAsync("/odata/Parts?$count=true&$select=Id");

        Assert.True(payload.GetProperty("@odata.count").GetInt32() > 100);
        Assert.Equal(100, payload.Values().Length);
        Assert.Contains("$skip", payload.GetProperty("@odata.nextLink").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Parts_TopAboveLimit_IsRejected()
    {
        using var response = await _client.GetAsync(new Uri("/odata/Parts?$top=1000", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Part_ByKey_ExpandsBom()
    {
        var skid = await FindPartAsync("Booster pump skid BPS-2x4");

        var payload = await _client.GetJsonAsync(
            $"/odata/Parts({skid.GetProperty("Id").GetInt32()})?$expand=BomLines($orderby=FindNumber;$expand=Child($select=Name))");

        var lines = payload.GetProperty("BomLines").EnumerateArray().ToList();
        Assert.NotEmpty(lines);
        Assert.Equal(10, lines[0].GetProperty("FindNumber").GetInt32());
        Assert.Contains(lines, l => l.GetProperty("Child").GetProperty("Name").GetString() == LevellingFoot);
    }

    [Fact]
    public async Task Part_UnknownKey_IsNotFound()
    {
        using var response = await _client.GetAsync(new Uri("/odata/Parts(999999)", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task BomLines_FilterByChild_ExpandsParent()
    {
        var foot = await FindPartAsync(LevellingFoot);

        var payload = await _client.GetJsonAsync(
            $"/odata/BomLines?$filter=ChildPartId eq {foot.GetProperty("Id").GetInt32()}&$expand=Parent($select=Name)&$orderby=Parent/Name");

        Assert.Equal(
            ["Booster pump skid BPS-2x4", "Support leg 900 mm"],
            payload.Values().Select(l => l.GetProperty("Parent").GetProperty("Name").GetString()));
    }

    [Fact]
    public async Task WhereUsed_WalksUpToTheProducts()
    {
        var foot = await FindPartAsync(LevellingFoot);
        var footId = foot.GetProperty("Id").GetInt32();

        var entries = (await _client.GetJsonAsync($"/odata/Parts({footId})/WhereUsed()")).Values();

        var levelOne = entries.Where(e => e.GetProperty("Level").GetInt32() == 1).ToList();
        Assert.Equal(["Booster pump skid BPS-2x4", "Support leg 900 mm"], levelOne.Select(e => e.GetProperty("ParentName").GetString()).Order());
        Assert.All(levelOne, e => Assert.Equal(footId, e.GetProperty("ChildPartId").GetInt32()));
        Assert.Contains(entries, e => e.GetProperty("Level").GetInt32() >= 2);

        // Every higher-level entry continues from a parent found one level below.
        var parentsByLevel = entries.ToLookup(e => e.GetProperty("Level").GetInt32(), e => e.GetProperty("ParentPartId").GetInt32());
        Assert.All(
            entries.Where(e => e.GetProperty("Level").GetInt32() > 1),
            e => Assert.Contains(e.GetProperty("ChildPartId").GetInt32(), parentsByLevel[e.GetProperty("Level").GetInt32() - 1]));
    }

    [Fact]
    public async Task WhereUsed_SupportsQueryOptions()
    {
        var foot = await FindPartAsync(LevellingFoot);

        var entries = (await _client.GetJsonAsync(
            $"/odata/Parts({foot.GetProperty("Id").GetInt32()})/WhereUsed()?$filter=Level eq 1&$orderby=ParentName desc")).Values();

        Assert.Equal(["Support leg 900 mm", "Booster pump skid BPS-2x4"], entries.Select(e => e.GetProperty("ParentName").GetString()));
    }

    [Fact]
    public async Task WhereUsed_UnknownPart_IsNotFound()
    {
        using var response = await _client.GetAsync(new Uri("/odata/Parts(999999)/WhereUsed()", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ChangeRequests_FilterByStatus_ExpandsAffectedParts()
    {
        var payload = await _client.GetJsonAsync("/odata/ChangeRequests?$filter=Status eq 'Implemented'&$expand=AffectedParts($select=Number)");

        Assert.NotEmpty(payload.Values());
        Assert.All(payload.Values(), cr =>
        {
            Assert.Equal("Implemented", cr.GetProperty("Status").GetString());
            Assert.NotEqual(JsonValueKind.Null, cr.GetProperty("ClosedAt").ValueKind);
            Assert.NotEmpty(cr.GetProperty("AffectedParts").EnumerateArray());
        });
    }

    private async Task<JsonElement> FindPartAsync(string name) =>
        Assert.Single((await _client.GetJsonAsync($"/odata/Parts?$filter=Name eq '{Uri.EscapeDataString(name)}' and State eq 'Released'")).Values());
}
