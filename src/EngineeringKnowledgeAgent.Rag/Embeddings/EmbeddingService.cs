using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace EngineeringKnowledgeAgent.Rag.Embeddings;

/// <summary>
/// The only way to compute embeddings, so that the asymmetric prompts of the model
/// (instruction for queries, none for documents) are applied consistently.
/// </summary>
public sealed class EmbeddingService(
    IEmbeddingGenerator<string, Embedding<float>> generator,
    IOptions<EmbeddingOptions> options)
{
    private const int BatchSize = 16;

    private readonly EmbeddingOptions _options = options.Value;

    public string Model => _options.Model;

    public async Task<IReadOnlyList<ReadOnlyMemory<float>>> EmbedDocumentsAsync(
        IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(texts);

        var vectors = new List<ReadOnlyMemory<float>>(texts.Count);
        foreach (var batch in texts.Chunk(BatchSize))
        {
            var embeddings = await generator.GenerateAsync(batch, cancellationToken: cancellationToken).ConfigureAwait(false);
            if (embeddings.Count != batch.Length)
            {
                throw new InvalidOperationException($"Expected {batch.Length} embeddings, got {embeddings.Count}.");
            }

            vectors.AddRange(embeddings.Select(e => Validate(e.Vector)));
        }

        return vectors;
    }

    public async Task<ReadOnlyMemory<float>> EmbedQueryAsync(string query, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);

        var input = string.IsNullOrEmpty(_options.QueryInstruction)
            ? query
            : $"Instruct: {_options.QueryInstruction}\nQuery: {query}";
        var embeddings = await generator.GenerateAsync([input], cancellationToken: cancellationToken).ConfigureAwait(false);
        return Validate(embeddings[0].Vector);
    }

    private ReadOnlyMemory<float> Validate(ReadOnlyMemory<float> vector) =>
        vector.Length == _options.Dimensions
            ? vector
            : throw new InvalidOperationException(
                $"Model '{_options.Model}' returned {vector.Length} dimensions, but {_options.Dimensions} are configured.");
}
