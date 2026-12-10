using Microsoft.Data.SqlTypes;

namespace EngineeringKnowledgeAgent.Rag.Storage;

public class RagDocument
{
    public int Id { get; set; }

    /// <summary>Path relative to the corpus root with forward slashes, for example <c>synthetic/DOC-40001-….md</c>.</summary>
    public required string SourcePath { get; set; }

    public required string Title { get; set; }

    public string? Number { get; set; }

    public string? Revision { get; set; }

    public string? Type { get; set; }

    public string? State { get; set; }

    /// <summary>SHA-256 of the source file.</summary>
    public required string ContentHash { get; set; }

    /// <summary>Hash of everything else that changes the stored chunks: pipeline version, chunking and embedding settings.</summary>
    public required string PipelineHash { get; set; }

    public ICollection<RagDocumentPart> Parts { get; } = [];

    public ICollection<RagChunk> Chunks { get; } = [];
}

/// <summary>A part number the document applies to; joins documents with PLM data.</summary>
public class RagDocumentPart
{
    public int DocumentId { get; set; }

    public required string PartNumber { get; set; }
}

public class RagChunk
{
    public int Id { get; set; }

    public int DocumentId { get; set; }

    public RagDocument? Document { get; set; }

    /// <summary>Position of the chunk in its document, starting at 0.</summary>
    public int Ordinal { get; set; }

    public string? Section { get; set; }

    public int? PageStart { get; set; }

    public int? PageEnd { get; set; }

    public required string Content { get; set; }

    public required string EmbeddingModel { get; set; }

    public SqlVector<float> Embedding { get; set; }
}
