using Microsoft.Extensions.AI;

namespace EngineeringKnowledgeAgent.Rag.Tests;

internal sealed class FakeEmbeddingGenerator(int dimensions) : IEmbeddingGenerator<string, Embedding<float>>
{
    public List<string> Inputs { get; } = [];

    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
    {
        var batch = values.ToList();
        Inputs.AddRange(batch);
        return Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(
            batch.Select(_ => new Embedding<float>(Enumerable.Repeat(0.5f, dimensions).ToArray()))));
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}
