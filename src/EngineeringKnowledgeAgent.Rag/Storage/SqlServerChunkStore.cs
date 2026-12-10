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

    // Chunks and part links are removed by cascade.
    public Task DeleteAsync(string sourcePath, CancellationToken cancellationToken = default) =>
        db.Documents.Where(d => d.SourcePath == sourcePath).ExecuteDeleteAsync(cancellationToken);
}
