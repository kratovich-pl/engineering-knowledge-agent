using System.Text.Json;
using EngineeringKnowledgeAgent.Agent.Tools;

namespace EngineeringKnowledgeAgent.Agent.Tests;

public sealed class AgentToolsTests(SeededPlmApi api) : IDisposable
{
    private readonly ToolHarness _harness = new(api.CreateClient);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task Get_part_returns_all_revisions_newest_first()
    {
        var result = await _harness.InvokeAsync(AgentTools.GetPart, ("number", "PUR-30088"));

        var revisions = result.GetProperty("revisions").EnumerateArray().ToList();
        Assert.NotEmpty(revisions);
        Assert.All(revisions, r => Assert.Equal("PUR-30088", r.GetProperty("number").GetString()));
        var letters = revisions.Select(r => r.GetProperty("revision").GetString()).ToList();
        Assert.Equal(letters.OrderDescending(StringComparer.Ordinal), letters);
        Assert.Equal("PLM part PUR-30088", result.GetProperty("source").GetString());
    }

    [Fact]
    public async Task Get_bom_returns_the_components_of_the_released_revision()
    {
        var result = await _harness.InvokeAsync(AgentTools.GetBom, ("number", "ASM-10010"));

        Assert.Equal("Released", result.GetProperty("assembly").GetProperty("state").GetString());
        var components = result.GetProperty("components").EnumerateArray().ToList();
        Assert.Contains(components, c => c.GetProperty("number").GetString() == "ASM-10004" && c.GetProperty("quantity").GetDecimal() == 2);
        Assert.False(result.GetProperty("truncated").GetBoolean());
    }

    [Fact]
    public async Task Where_used_names_each_step_up_to_the_products()
    {
        var result = await _harness.InvokeAsync(AgentTools.WhereUsed, ("number", "PUR-30088"));

        var usage = result.GetProperty("usedIn").EnumerateArray().ToList();
        Assert.All(usage.Where(u => u.GetProperty("level").GetInt32() == 1),
            u => Assert.Equal("PUR-30088", u.GetProperty("contains").GetString()));
        Assert.Contains(usage, u => u.GetProperty("level").GetInt32() > 1);
        Assert.All(usage, u => Assert.Equal(JsonValueKind.String, u.GetProperty("contains").ValueKind));
        Assert.Contains(usage, u => u.GetProperty("assembly").GetString() == "ASM-10010");
    }

    [Theory]
    [InlineData("XXX-99999", null, "There is no part")]
    [InlineData("x' or Number ne 'x", null, "There is no part")] // a quote cannot break out of the OData filter
    [InlineData("PUR-30088", "ZZ", "has no revision")]
    public async Task Unknown_parts_and_revisions_are_reported_as_errors(string number, string? revision, string expected)
    {
        var result = await _harness.InvokeAsync(AgentTools.GetBom, ("number", number), ("revision", revision));

        Assert.Contains(expected, result.GetProperty("error").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_unreachable_plm_is_reported_as_an_error()
    {
        using var http = new HttpClient { BaseAddress = new Uri("http://localhost:1/") };
        using var harness = new ToolHarness(() => http);

        var result = await harness.InvokeAsync(AgentTools.GetPart, ("number", "PUR-30088"));

        Assert.Equal("The PLM system is not available.", result.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Search_docs_returns_passages_with_a_citable_source()
    {
        var result = await _harness.InvokeAsync(AgentTools.SearchDocs, ("query", "safety"), ("partNumber", "PUR-30088"));

        Assert.Equal(
            ["DOC-1 rev A, Safety", "public/pumps.pdf, pages 10-11"],
            result.GetProperty("passages").EnumerateArray().Select(p => p.GetProperty("source").GetString()));
        Assert.Equal(["PUR-30088"], _harness.Store.LastFilter!.PartNumbers);
        Assert.False(result.TryGetProperty("note", out _));
    }

    [Theory]
    [InlineData("CPU-80-200")]
    [InlineData("BC-500")]
    [InlineData("BPS-2x4")]
    [InlineData("PUR-3008")]
    public async Task Search_docs_ignores_a_value_that_is_not_a_part_number(string value)
    {
        var result = await _harness.InvokeAsync(AgentTools.SearchDocs, ("query", "safety"), ("partNumber", value));

        Assert.Empty(_harness.Store.LastFilter!.PartNumbers);
        Assert.NotEmpty(result.GetProperty("passages").EnumerateArray());
        Assert.Contains("ignored", result.GetProperty("note").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Search_docs_searches_all_documents_when_no_document_lists_the_part()
    {
        _harness.Store.PartsWithoutDocuments.Add("PUR-99999");

        var result = await _harness.InvokeAsync(AgentTools.SearchDocs, ("query", "safety"), ("partNumber", " pur-99999 "));

        Assert.Empty(_harness.Store.LastFilter!.PartNumbers);
        Assert.NotEmpty(result.GetProperty("passages").EnumerateArray());
        Assert.Contains("PUR-99999", result.GetProperty("note").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Instructions_name_no_source_that_could_be_copied_into_an_answer() =>
        Assert.DoesNotMatch("DOC-[0-9]{5}|(ASM|MFG|PUR)-[0-9]{5}", EngineeringAgent.Instructions);
}
