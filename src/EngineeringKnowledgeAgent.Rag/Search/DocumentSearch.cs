using EngineeringKnowledgeAgent.Rag.Embeddings;
using EngineeringKnowledgeAgent.Rag.Storage;

namespace EngineeringKnowledgeAgent.Rag.Search;

/// <summary>Semantic search over the ingested documents; the retrieval API of the agent.</summary>
public sealed class DocumentSearch(EmbeddingService embeddings, IChunkStore store)
{
    public const int DefaultTop = 5;

    /// <summary>Upper limit, so that one tool call cannot fill the context window.</summary>
    public const int MaxTop = 20;

    /// <param name="query">Question in natural language.</param>
    /// <param name="filter">Optional metadata filters.</param>
    /// <param name="top">Number of passages, limited to 1–<see cref="MaxTop"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task<IReadOnlyList<SearchResult>> SearchAsync(
        string query, SearchFilter? filter = null, int top = DefaultTop, CancellationToken cancellationToken = default)
    {
        var vector = await embeddings.EmbedQueryAsync(query, cancellationToken).ConfigureAwait(false);
        return await store
            .SearchAsync(vector, embeddings.Model, filter ?? new SearchFilter(), Math.Clamp(top, 1, MaxTop), cancellationToken)
            .ConfigureAwait(false);
    }
}
