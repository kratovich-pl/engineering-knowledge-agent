using EngineeringKnowledgeAgent.PlmApi.Data;
using Microsoft.EntityFrameworkCore;

namespace EngineeringKnowledgeAgent.PlmApi.OData;

/// <summary>Multi-level where-used: walks the BOM upwards one level per query.</summary>
public static class WhereUsedQuery
{
    /// <summary>Guards against runaway queries; real product structures are far shallower.</summary>
    private const int MaxLevels = 20;

    public static async Task<IReadOnlyList<WhereUsedEntry>> RunAsync(
        PlmDbContext db, int partId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);

        var entries = new List<WhereUsedEntry>();
        var visited = new HashSet<int> { partId };
        List<int> frontier = [partId];

        for (var level = 1; frontier.Count > 0 && level <= MaxLevels; level++)
        {
            var current = frontier;
            var lines = await db.BomLines
                .AsNoTracking()
                .Where(l => current.Contains(l.ChildPartId))
                .OrderBy(l => l.Parent.Number).ThenBy(l => l.Parent.Revision).ThenBy(l => l.FindNumber)
                .Select(l => new WhereUsedEntry
                {
                    Level = level,
                    BomLineId = l.Id,
                    ChildPartId = l.ChildPartId,
                    ParentPartId = l.ParentPartId,
                    ParentNumber = l.Parent.Number,
                    ParentRevision = l.Parent.Revision,
                    ParentName = l.Parent.Name,
                    ParentState = l.Parent.State,
                    FindNumber = l.FindNumber,
                    Quantity = l.Quantity,
                })
                .ToListAsync(cancellationToken);

            entries.AddRange(lines);

            // A parent reached on two paths is walked once, at its lowest level; this also stops cycles.
            frontier = [.. lines.Select(l => l.ParentPartId).Distinct().Where(visited.Add)];
        }

        return entries;
    }
}
