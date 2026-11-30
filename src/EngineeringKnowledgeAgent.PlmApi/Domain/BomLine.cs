namespace EngineeringKnowledgeAgent.PlmApi.Domain;

/// <summary>
/// A single-level BOM relationship: <see cref="Parent"/> contains <see cref="Quantity"/>
/// of <see cref="Child"/>. Multi-level BOMs are formed by children that have BOM lines
/// of their own.
/// </summary>
public class BomLine
{
    public int Id { get; set; }

    public int ParentPartId { get; set; }

    public Part Parent { get; set; } = null!;

    public int ChildPartId { get; set; }

    public Part Child { get; set; } = null!;

    /// <summary>Position of the line in the parent's BOM, unique per parent.</summary>
    public int FindNumber { get; set; }

    public decimal Quantity { get; set; }

    /// <summary>Optional reference designators, e.g. "R1, R2".</summary>
    public string? ReferenceDesignator { get; set; }
}
