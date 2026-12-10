namespace EngineeringKnowledgeAgent.Rag.Chunking;

/// <summary>Configuration section <c>Rag:Chunking</c>. Sizes are estimated tokens.</summary>
public sealed class ChunkingOptions
{
    public const string SectionName = "Rag:Chunking";

    public int MaxTokens { get; set; } = 500;

    public int OverlapTokens { get; set; } = 80;
}
