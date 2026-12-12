using System.Diagnostics;
using EngineeringKnowledgeAgent.Rag.Embeddings;
using EngineeringKnowledgeAgent.Rag.Storage;

namespace EngineeringKnowledgeAgent.Rag.Search;

/// <summary>Semantic search over the ingested documents; the retrieval API of the agent.</summary>
public sealed class DocumentSearch(EmbeddingService embeddings, IChunkStore store)
{
    public const int DefaultTop = 5;

    /// <summary>Upper limit, so that one tool call cannot fill the context window.</summary>
    public const int MaxTop = 20;

    /// <summary>Name of the activity source and meter of retrieval.</summary>
    public const string SourceName = "EngineeringKnowledgeAgent.Rag";

    private static readonly ActivitySource Telemetry = new(SourceName);

    /// <param name="query">Question in natural language.</param>
    /// <param name="filter">Optional metadata filters.</param>
    /// <param name="top">Number of passages, limited to 1–<see cref="MaxTop"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task<IReadOnlyList<SearchResult>> SearchAsync(
        string query, SearchFilter? filter = null, int top = DefaultTop, CancellationToken cancellationToken = default)
    {
        var vector = await embeddings.EmbedQueryAsync(query, cancellationToken).ConfigureAwait(false);
        var count = Math.Clamp(top, 1, MaxTop);
        using var activity = Telemetry.StartActivity("vector_search");
        activity?.SetTag("db.vector.query.top_k", count);
        var results = await store
            .SearchAsync(vector, embeddings.Model, filter ?? new SearchFilter(), count, cancellationToken)
            .ConfigureAwait(false);
        activity?.SetTag("db.response.returned_rows", results.Count);
        return results;
    }
}
