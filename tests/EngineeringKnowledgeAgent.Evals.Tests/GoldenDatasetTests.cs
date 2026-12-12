using System.Text.Json;
using System.Text.RegularExpressions;
using EngineeringKnowledgeAgent.Agent.Tools;
using EngineeringKnowledgeAgent.Evals.Dataset;
using EngineeringKnowledgeAgent.PlmApi.Data.Seed;
using EngineeringKnowledgeAgent.Rag.Chunking;
using EngineeringKnowledgeAgent.Rag.Documents;
using Microsoft.Extensions.AI;

namespace EngineeringKnowledgeAgent.Evals.Tests;

/// <summary>Checks the golden dataset against what it describes: the corpus, the PLM seed data and the tools.</summary>
public sealed partial class GoldenDatasetTests
{
    private static readonly string Root = FindRoot();

    private static readonly GoldenDataset Dataset =
        GoldenDataset.Parse(File.ReadAllText(Path.Combine(Root, "evals", "golden.yaml")));

    private static readonly PlmSeedData Plm = PlmSeedData.Create();

    [Fact]
    public void HasThirtyToFiftyCompleteCasesOfEveryCategory()
    {
        Assert.InRange(Dataset.Cases.Count, 30, 50);
        Assert.Equal(Dataset.Cases.Count, Dataset.Cases.Select(c => c.Id).Distinct(StringComparer.Ordinal).Count());
        Assert.All(Enum.GetValues<CaseCategory>(), category => Assert.Contains(Dataset.Cases, c => c.Category == category));
        Assert.All(Dataset.Cases, c =>
        {
            Assert.False(string.IsNullOrWhiteSpace(c.Id));
            Assert.False(string.IsNullOrWhiteSpace(c.Question), c.Id);
            Assert.False(string.IsNullOrWhiteSpace(c.Answer), c.Id);
        });
    }

    [Fact]
    public void EveryCaseExpectsWhatItsCategoryMeans()
    {
        Assert.All(Dataset.Cases, c =>
        {
            var tools = c.ToolCalls.Select(t => t.Tool).ToList();
            var writes = tools.Contains(AgentTools.CreateChangeRequest);
            var searches = tools.Contains(AgentTools.SearchDocs);
            var readsPlm = tools.Any(t => t is AgentTools.GetPart or AgentTools.GetBom or AgentTools.WhereUsed);

            Assert.True(writes == (c.Category == CaseCategory.Approval), $"{c.Id}: writes only in approval cases");
            Assert.True(writes == c.Approval.HasValue, $"{c.Id}: a write needs a decision, and only a write");
            Assert.True(searches == (c.Sources.Count > 0), $"{c.Id}: a search needs expected sources, and only a search");
            if (c.Category == CaseCategory.Docs)
            {
                Assert.True(searches && !readsPlm, c.Id);
            }
            else if (c.Category == CaseCategory.Plm)
            {
                Assert.True(readsPlm && !searches, c.Id);
            }
            else if (c.Category == CaseCategory.Mixed)
            {
                Assert.True(readsPlm && searches, c.Id);
            }
        });
    }

    [Fact]
    public void EveryExpectedPassageIsInAChunkOfItsDocument()
    {
        var chunks = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var missing = new List<string>();
        foreach (var c in Dataset.Cases)
        {
            foreach (var passage in c.Sources.SelectMany(s => s.Alternatives.Prepend(s)))
            {
                if (!chunks.TryGetValue(passage.Document, out var texts))
                {
                    chunks[passage.Document] = texts = Chunks(passage.Document);
                }

                if (string.IsNullOrWhiteSpace(passage.Quote)
                    || !texts.Any(t => t.Contains(Normalize(passage.Quote), StringComparison.Ordinal)))
                {
                    missing.Add($"{c.Id}: '{passage.Quote}' in {passage.Document}");
                }
            }
        }

        Assert.Empty(missing);
    }

    [Fact]
    public void EveryExpectedCallFitsTheToolDefinitions()
    {
        // Creating the tools only reads their signatures; the services are used when a tool runs.
        var parameters = new AgentTools(null!, new ChangeRequestAuthor("test")).Create()
            .OfType<AIFunction>()
            .ToDictionary(
                f => f.Name,
                f => f.JsonSchema.GetProperty("properties").EnumerateObject().Select(p => p.Name).ToList());

        Assert.All(Dataset.Cases, c => Assert.All(c.ToolCalls, call =>
        {
            Assert.True(parameters.TryGetValue(call.Tool, out var names), $"{c.Id}: unknown tool '{call.Tool}'");
            Assert.All(call.Arguments.Keys, key => Assert.Contains(key, names!));
        }));
    }

    [Fact]
    public void EveryExpectedCallUsesExistingParts()
    {
        Assert.All(Dataset.Cases.Where(c => c.Category != CaseCategory.Refusal), c => Assert.All(c.ToolCalls, call =>
        {
            if (call.Arguments.TryGetValue("number", out var number))
            {
                Assert.Contains(Plm.Parts, p => p.Number == (string)number);
            }

            if (call.Tool == AgentTools.CreateChangeRequest)
            {
                var affected = JsonSerializer.SerializeToElement(call.Arguments["affectedParts"]);
                Assert.All(affected.EnumerateArray(), item => Assert.Contains(
                    Plm.Parts,
                    p => p.Number == item.GetProperty("number").GetString()
                        && p.Revision == item.GetProperty("revision").GetString()));
            }
        }));
    }

    [Fact]
    public void EveryMentionedIdentifierExistsExceptInRefusals()
    {
        var known = Plm.Parts.Select(p => p.Number)
            .Concat(Plm.ChangeRequests.Select(r => r.Number))
            .Concat(Plm.Documents.Select(d => d.Number))
            .ToHashSet(StringComparer.Ordinal);

        Assert.All(Dataset.Cases.Where(c => c.Category != CaseCategory.Refusal), c => Assert.All(
            Identifier().Matches($"{c.Question} {c.Answer}").Select(m => m.Value),
            id => Assert.Contains(id, known)));
    }

    private static List<string> Chunks(string document)
    {
        var path = Path.Combine(Root, "corpus", document);
        var parsed = Path.GetExtension(path) == ".pdf"
            ? PdfDocumentParser.Parse(File.ReadAllBytes(path), document)
            : MarkdownDocumentParser.Parse(File.ReadAllText(path), document);
        return Chunker.Split(parsed.Blocks, new ChunkingOptions()).Select(c => Normalize(c.Content)).ToList();
    }

    private static string Normalize(string text) => Whitespace().Replace(text, " ").Trim();

    private static string FindRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "EngineeringKnowledgeAgent.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Repository root not found.");
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"\b(ASM|MFG|PUR|DOC)-\d{5}\b|\bCR-\d{6}\b")]
    private static partial Regex Identifier();
}
