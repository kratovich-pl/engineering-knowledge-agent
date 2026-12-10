namespace EngineeringKnowledgeAgent.Rag.Documents;

/// <summary>A source file turned into text blocks that remember where they came from.</summary>
public sealed record ParsedDocument(DocumentMetadata Metadata, IReadOnlyList<TextBlock> Blocks);

/// <summary>Document-level metadata; for synthetic documents it comes from the YAML front matter.</summary>
public sealed record DocumentMetadata(string Title)
{
    public string? Number { get; init; }

    public string? Revision { get; init; }

    public string? Type { get; init; }

    public string? State { get; init; }

    public IReadOnlyList<string> Parts { get; init; } = [];
}

/// <summary>A paragraph, list, table or code block.</summary>
/// <param name="Text">Block text.</param>
/// <param name="Headings">Heading path of the block, outermost first.</param>
/// <param name="Page">1-based page of the file (PDF only).</param>
public sealed record TextBlock(string Text, IReadOnlyList<string> Headings, int? Page = null);
