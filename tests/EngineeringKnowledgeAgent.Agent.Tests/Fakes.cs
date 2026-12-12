using System.Runtime.CompilerServices;
using EngineeringKnowledgeAgent.Rag.Search;
using EngineeringKnowledgeAgent.Rag.Storage;
using Microsoft.Extensions.AI;

namespace EngineeringKnowledgeAgent.Agent.Tests;

internal sealed class FakeEmbeddingGenerator : IEmbeddingGenerator<string, Embedding<float>>
{
    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(values.Select(_ => new Embedding<float>(new float[] { 1 }))));

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}

internal sealed class FakeChunkStore : IChunkStore
{
    public SearchFilter? LastFilter { get; private set; }

    /// <summary>A search filtered by one of these parts finds nothing.</summary>
    public HashSet<string> PartsWithoutDocuments { get; } = [];

    public Task<IReadOnlyList<SearchResult>> SearchAsync(
        ReadOnlyMemory<float> query, string embeddingModel, SearchFilter filter, int top, CancellationToken cancellationToken = default)
    {
        LastFilter = filter;
        IReadOnlyList<SearchResult> results =
        [
            new(1, "Isolate the pump.", 0.1, new Citation("synthetic/seal.md", "Seal") { DocumentNumber = "DOC-1", Revision = "A", Section = "Safety" }),
            new(2, "Cavitation.", 0.2, new Citation("public/pumps.pdf", "Pumps") { PageStart = 10, PageEnd = 11 }),
        ];
        return Task.FromResult(filter.PartNumbers.Any(PartsWithoutDocuments.Contains) ? [] : results);
    }

    public Task<IReadOnlyDictionary<string, DocumentHashes>> GetHashesAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task ReplaceAsync(RagDocument document, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task DeleteAsync(string sourcePath, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}

/// <summary>A model that answers with the prepared messages in order and remembers what it was sent.</summary>
internal sealed class ScriptedChatClient(params ChatMessage[] replies) : IChatClient
{
    private readonly Queue<ChatMessage> _replies = new(replies);

    public List<(List<ChatMessage> Messages, ChatOptions? Options)> Requests { get; } = [];

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        Requests.Add(([.. messages], options));
        return Task.FromResult(new ChatResponse(_replies.Dequeue()));
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var response = await GetResponseAsync(messages, options, cancellationToken);
        foreach (var update in response.ToChatResponseUpdates())
        {
            yield return update;
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}
