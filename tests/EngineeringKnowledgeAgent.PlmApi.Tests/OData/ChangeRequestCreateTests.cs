using System.Net;
using System.Text.Json;
using EngineeringKnowledgeAgent.PlmApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace EngineeringKnowledgeAgent.PlmApi.Tests.OData;

/// <summary>POST /odata/ChangeRequests. Has its own database, so creating rows does not disturb the read tests.</summary>
public sealed class ChangeRequestCreateTests(PlmApiFactory api) : IClassFixture<PlmApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly HttpClient _client = api.CreateClient();

    [Fact]
    public async Task Post_WithODataBind_CreatesNewChangeRequest()
    {
        var partIds = await ReleasedPartIdsAsync(2);

        using var response = await _client.PostJsonAsync("/odata/ChangeRequests", new Dictionary<string, object?>
        {
            ["Title"] = "  Replace levelling foot supplier  ",
            ["Description"] = "Current supplier discontinues the M16 foot.",
            ["Priority"] = "High",
            ["RequestedBy"] = "engineer@example.com",
            // Server-owned fields: must be ignored.
            ["Number"] = "CR-999999",
            ["Status"] = "Implemented",
            ["AffectedParts@odata.bind"] = partIds.Select(id => $"Parts({id})").ToArray(),
        });
        var body = await response.Content.ReadAsStringAsync(Ct);

        Assert.True(response.StatusCode == HttpStatusCode.Created, body);
        var created = JsonDocument.Parse(body).RootElement;
        var id = created.GetProperty("Id").GetInt32();
        Assert.Equal("Replace levelling foot supplier", created.GetProperty("Title").GetString());
        Assert.Equal("New", created.GetProperty("Status").GetString());
        Assert.Matches("^CR-[0-9]{6}$", created.GetProperty("Number").GetString());
        Assert.NotEqual("CR-999999", created.GetProperty("Number").GetString());
        Assert.EndsWith($"ChangeRequests({id})", response.Headers.Location?.ToString(), StringComparison.Ordinal);

        await using var db = api.CreateDbContext();
        var stored = await db.ChangeRequests.Include(cr => cr.AffectedParts).SingleAsync(cr => cr.Id == id, Ct);
        Assert.Equal(ChangeRequestPriority.High, stored.Priority);
        Assert.Null(stored.ClosedAt);
        Assert.Equal(partIds.Order(), stored.AffectedParts.Select(p => p.Id).Order());
    }

    [Fact]
    public async Task Post_WithNestedPartKeys_CreatesChangeRequest()
    {
        var partId = (await ReleasedPartIdsAsync(1))[0];

        using var response = await _client.PostJsonAsync("/odata/ChangeRequests", new
        {
            Title = "Clarify torque spec",
            Priority = "Low",
            RequestedBy = "engineer@example.com",
            AffectedParts = new[] { new { Id = partId } },
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Post_AssignsConsecutiveNumbers()
    {
        var partId = (await ReleasedPartIdsAsync(1))[0];

        var first = await CreateAsync(partId);
        var second = await CreateAsync(partId);

        Assert.Equal(NumberOf(first) + 1, NumberOf(second));
    }

    public static TheoryData<string, object> InvalidBodies => new()
    {
        { "missing title", new { Priority = "Low", RequestedBy = "a@example.com", AffectedParts = new[] { new { Id = 1 } } } },
        { "blank requester", new { Title = "T", Priority = "Low", RequestedBy = " ", AffectedParts = new[] { new { Id = 1 } } } },
        { "no affected parts", new { Title = "T", Priority = "Low", RequestedBy = "a@example.com" } },
        { "unknown part", new { Title = "T", Priority = "Low", RequestedBy = "a@example.com", AffectedParts = new[] { new { Id = 999999 } } } },
        { "title too long", new { Title = new string('x', 201), Priority = "Low", RequestedBy = "a@example.com", AffectedParts = new[] { new { Id = 1 } } } },
    };

    [Theory]
    [MemberData(nameof(InvalidBodies))]
    public async Task Post_InvalidBody_IsRejected(string reason, object body)
    {
        await using var db = api.CreateDbContext();
        var before = await db.ChangeRequests.CountAsync(Ct);

        using var response = await _client.PostJsonAsync("/odata/ChangeRequests", body);

        Assert.True(response.StatusCode == HttpStatusCode.BadRequest, $"{reason}: {(int)response.StatusCode}");
        Assert.Equal(before, await db.ChangeRequests.CountAsync(Ct));
    }

    private async Task<JsonElement> CreateAsync(int partId)
    {
        using var response = await _client.PostJsonAsync("/odata/ChangeRequests", new
        {
            Title = "Numbering check",
            Priority = "Medium",
            RequestedBy = "engineer@example.com",
            AffectedParts = new[] { new { Id = partId } },
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct)).RootElement.Clone();
    }

    private static int NumberOf(JsonElement changeRequest) =>
        int.Parse(changeRequest.GetProperty("Number").GetString()!.AsSpan(3), System.Globalization.CultureInfo.InvariantCulture);

    private async Task<List<int>> ReleasedPartIdsAsync(int count)
    {
        await using var db = api.CreateDbContext();
        return await db.Parts.Where(p => p.State == LifecycleState.Released).OrderBy(p => p.Id).Select(p => p.Id).Take(count).ToListAsync(Ct);
    }
}
