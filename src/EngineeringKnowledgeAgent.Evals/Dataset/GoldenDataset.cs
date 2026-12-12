using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace EngineeringKnowledgeAgent.Evals.Dataset;

/// <summary>The reference questions of the evals; the format is described in <c>evals/README.md</c>.</summary>
public sealed class GoldenDataset
{
    public int Version { get; set; }

    public List<GoldenCase> Cases { get; set; } = [];

    /// <summary>Reads the YAML form. An unknown field is an error, so that a typo cannot drop an expectation.</summary>
    public static GoldenDataset Parse(string yaml)
    {
        ArgumentNullException.ThrowIfNull(yaml);

        var deserializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .WithDuplicateKeyChecking()
            .Build();
        return deserializer.Deserialize<GoldenDataset>(yaml)
            ?? throw new InvalidDataException("The dataset is empty.");
    }
}

public sealed class GoldenCase
{
    public string Id { get; set; } = string.Empty;

    public CaseCategory Category { get; set; }

    public string Question { get; set; } = string.Empty;

    /// <summary>What a correct answer says.</summary>
    public string Answer { get; set; } = string.Empty;

    /// <summary>Passages retrieval is expected to find.</summary>
    public List<ExpectedSource> Sources { get; set; } = [];

    /// <summary>Calls the agent has to make.</summary>
    public List<ExpectedToolCall> ToolCalls { get; set; } = [];

    /// <summary>The decision to give when the agent asks for approval.</summary>
    public ApprovalDecision? Approval { get; set; }
}

public enum CaseCategory
{
    Docs,
    Plm,
    Mixed,
    Approval,
    Refusal,
}

public enum ApprovalDecision
{
    Approve,
    Reject,
}

/// <summary>A passage of the corpus, identified by a quote because chunk ids change on every ingestion.</summary>
public class SourcePassage
{
    /// <summary>File path relative to the corpus folder.</summary>
    public string Document { get; set; } = string.Empty;

    public string Quote { get; set; } = string.Empty;
}

public sealed class ExpectedSource : SourcePassage
{
    /// <summary>Passages that state the same fact and count as well.</summary>
    public List<SourcePassage> Alternatives { get; set; } = [];
}

public sealed class ExpectedToolCall
{
    public string Tool { get; set; } = string.Empty;

    /// <summary>Only these arguments are compared with those of the actual call.</summary>
    public Dictionary<string, object> Arguments { get; set; } = [];
}
