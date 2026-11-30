namespace EngineeringKnowledgeAgent.PlmApi.Domain;

/// <summary>
/// Metadata of a technical document. The content itself lives in the RAG corpus;
/// <see cref="SourcePath"/> links the two.
/// </summary>
public class Document
{
    public int Id { get; set; }

    public required string Number { get; set; }

    public required string Revision { get; set; }

    public required string Title { get; set; }

    public DocumentType Type { get; set; }

    public LifecycleState State { get; set; }

    /// <summary>Path of the document file relative to the document corpus root.</summary>
    public string? SourcePath { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ModifiedAt { get; set; }

    public ICollection<Part> Parts { get; } = [];
}
