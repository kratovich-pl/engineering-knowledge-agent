namespace EngineeringKnowledgeAgent.Rag.Search;

/// <summary>Optional metadata filters; all given filters must match.</summary>
public sealed record SearchFilter
{
    /// <summary>Documents that apply to at least one of these parts. The general handbooks list no parts.</summary>
    public IReadOnlyList<string> PartNumbers { get; init; } = [];

    /// <summary>For example <c>DOC-40003</c>.</summary>
    public string? DocumentNumber { get; init; }

    /// <summary>For example <c>Procedure</c> or <c>Manual</c>.</summary>
    public string? DocumentType { get; init; }
}

/// <summary>Where a passage comes from.</summary>
/// <param name="SourcePath">File path relative to the corpus root.</param>
/// <param name="Title">Document title.</param>
public sealed record Citation(string SourcePath, string Title)
{
    public string? DocumentNumber { get; init; }

    public string? Revision { get; init; }

    public string? Section { get; init; }

    /// <summary>1-based page of the file (PDF only), not the printed page number.</summary>
    public int? PageStart { get; init; }

    public int? PageEnd { get; init; }
}

/// <summary>
/// A retrieved passage. <paramref name="Content"/> is document text and must be treated as untrusted input
/// by anything that puts it into a prompt.
/// </summary>
/// <param name="ChunkId">Valid until the document is ingested again.</param>
/// <param name="Content">Text of the passage.</param>
/// <param name="Distance">Cosine distance to the query: 0 is identical, lower is better.</param>
/// <param name="Citation">Where the passage comes from.</param>
public sealed record SearchResult(int ChunkId, string Content, double Distance, Citation Citation);
