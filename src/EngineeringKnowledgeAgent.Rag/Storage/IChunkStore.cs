namespace EngineeringKnowledgeAgent.Rag.Storage;

/// <summary>What the pipeline needs from the vector store; another store can be added behind it.</summary>
public interface IChunkStore
{
    /// <summary>Hashes of all stored documents, by source path.</summary>
    Task<IReadOnlyDictionary<string, DocumentHashes>> GetHashesAsync(CancellationToken cancellationToken = default);

    /// <summary>Atomically replaces the document with the same source path, including its chunks.</summary>
    Task ReplaceAsync(RagDocument document, CancellationToken cancellationToken = default);

    Task DeleteAsync(string sourcePath, CancellationToken cancellationToken = default);
}

public sealed record DocumentHashes(string ContentHash, string PipelineHash);
