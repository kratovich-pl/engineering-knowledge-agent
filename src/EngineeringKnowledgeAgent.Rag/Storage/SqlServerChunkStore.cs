using EngineeringKnowledgeAgent.Rag.Search;
using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;

namespace EngineeringKnowledgeAgent.Rag.Storage;

public sealed class SqlServerChunkStore(RagDbContext db) : IChunkStore
{
    public async Task<IReadOnlyDictionary<string, DocumentHashes>> GetHashesAsync(CancellationToken cancellationToken = default) =>
        await db.Documents.AsNoTracking()
            .ToDictionaryAsync(
                d => d.SourcePath,
                d => new DocumentHashes(d.ContentHash, d.PipelineHash),
                StringComparer.Ordinal,
                cancellationToken)
            .ConfigureAwait(false);

    public async Task ReplaceAsync(RagDocument document, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);

        var transaction = await db.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (transaction.ConfigureAwait(false))
        {
            await DeleteAsync(document.SourcePath, cancellationToken).ConfigureAwait(false);
            db.Documents.Add(document);
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        db.ChangeTracker.Clear();
    }

    // Exact search: a full scan is fast at this corpus size and has 100 % recall (ADR 0001).
    public async Task<IReadOnlyList<SearchResult>> SearchAsync(
        ReadOnlyMemory<float> query,
        string embeddingModel,
        SearchFilter filter,
        int top,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var chunks = db.Chunks.AsNoTracking().Where(c => c.EmbeddingModel == embeddingModel);
        if (filter.PartNumbers.Count > 0)
        {
            var parts = filter.PartNumbers.ToArray();
            chunks = chunks.Where(c => c.Document!.Parts.Any(p => parts.Contains(p.PartNumber)));
        }

        if (!string.IsNullOrWhiteSpace(filter.DocumentNumber))
        {
            chunks = chunks.Where(c => c.Document!.Number == filter.DocumentNumber);
        }

        if (!string.IsNullOrWhiteSpace(filter.DocumentType))
        {
            chunks = chunks.Where(c => c.Document!.Type == filter.DocumentType);
        }

        var vector = new SqlVector<float>(query);
        var matches = await chunks
            .Select(c => new
            {
                c.Id,
                c.Content,
                c.Section,
                c.PageStart,
                c.PageEnd,
                c.Document!.SourcePath,
                c.Document.Title,
                c.Document.Number,
                c.Document.Revision,
                Distance = EF.Functions.VectorDistance("cosine", c.Embedding, vector),
            })
            .OrderBy(m => m.Distance)
            .ThenBy(m => m.Id)
            .Take(top)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return [.. matches.Select(m => new SearchResult(m.Id, m.Content, m.Distance, new Citation(m.SourcePath, m.Title)
        {
            DocumentNumber = m.Number,
            Revision = m.Revision,
            Section = m.Section,
            PageStart = m.PageStart,
            PageEnd = m.PageEnd,
        }))];
    }

    // Chunks and part links are removed by cascade.
    public Task DeleteAsync(string sourcePath, CancellationToken cancellationToken = default) =>
        db.Documents.Where(d => d.SourcePath == sourcePath).ExecuteDeleteAsync(cancellationToken);
}
