namespace EngineeringKnowledgeAgent.PlmApi.Domain;

/// <summary>
/// One revision of a part. Every revision is its own row (as in Aras-style PLM),
/// identified by <see cref="Number"/> + <see cref="Revision"/>.
/// </summary>
public class Part
{
    public int Id { get; set; }

    public required string Number { get; set; }

    public required string Revision { get; set; }

    public required string Name { get; set; }

    public string? Description { get; set; }

    public PartType Type { get; set; }

    public LifecycleState State { get; set; }

    /// <summary>Unit of measure, e.g. "EA", "M", "KG".</summary>
    public string UnitOfMeasure { get; set; } = "EA";

    public string? Material { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ModifiedAt { get; set; }

    /// <summary>BOM lines where this part is the parent (its direct children).</summary>
    public ICollection<BomLine> BomLines { get; } = [];

    /// <summary>BOM lines where this part is the child (single-level where-used).</summary>
    public ICollection<BomLine> UsedIn { get; } = [];

    public ICollection<Document> Documents { get; } = [];

    public ICollection<ChangeRequest> ChangeRequests { get; } = [];
}
