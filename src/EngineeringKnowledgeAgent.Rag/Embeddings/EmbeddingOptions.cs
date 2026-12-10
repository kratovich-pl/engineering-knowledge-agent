namespace EngineeringKnowledgeAgent.Rag.Embeddings;

/// <summary>Configuration section <c>Rag:Embeddings</c>. Values live in configuration, not in code (see ADR 0001).</summary>
public sealed class EmbeddingOptions
{
    public const string SectionName = "Rag:Embeddings";

    public string Provider { get; set; } = string.Empty;

    public string Endpoint { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    public int Dimensions { get; set; }

    /// <summary>Task description prepended to queries only; documents are embedded as they are.</summary>
    public string QueryInstruction { get; set; } = string.Empty;
}
