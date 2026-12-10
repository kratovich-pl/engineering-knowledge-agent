using System.Security.Cryptography;
using System.Text;
using EngineeringKnowledgeAgent.Rag.Chunking;
using EngineeringKnowledgeAgent.Rag.Documents;
using EngineeringKnowledgeAgent.Rag.Embeddings;
using EngineeringKnowledgeAgent.Rag.Storage;
using Microsoft.Data.SqlTypes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EngineeringKnowledgeAgent.Rag.Ingestion;

public sealed record IngestionResult(int Ingested, int Unchanged, int Removed, int Chunks);

/// <summary>Load → parse → chunk → embed → store. Unchanged files are skipped.</summary>
public sealed partial class IngestionPipeline(
    EmbeddingService embeddings,
    IChunkStore store,
    IOptions<ChunkingOptions> chunking,
    ILogger<IngestionPipeline> logger)
{
    // Bump when parsing or chunking code changes the output, so stored documents are rebuilt.
    private const int PipelineVersion = 1;

    /// <param name="corpusRoot">Folder to ingest; source paths are stored relative to it.</param>
    /// <param name="prune">Also remove stored documents whose file is no longer in the folder.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task<IngestionResult> RunAsync(string corpusRoot, bool prune = false, CancellationToken cancellationToken = default)
    {
        var files = Directory.EnumerateFiles(corpusRoot, "*", SearchOption.AllDirectories)
            .Where(f => Path.GetExtension(f).ToUpperInvariant() is ".MD" or ".PDF")
            .Select(f => (FullPath: f, SourcePath: Path.GetRelativePath(corpusRoot, f).Replace('\\', '/')))
            .OrderBy(f => f.SourcePath, StringComparer.Ordinal)
            .ToList();
        var stored = await store.GetHashesAsync(cancellationToken).ConfigureAwait(false);
        var pipelineHash = PipelineHash();
        int ingested = 0, unchanged = 0, removed = 0, chunkCount = 0;

        foreach (var (fullPath, sourcePath) in files)
        {
            var content = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
            var hashes = new DocumentHashes(Convert.ToHexStringLower(SHA256.HashData(content)), pipelineHash);
            if (stored.TryGetValue(sourcePath, out var existing) && existing == hashes)
            {
                unchanged++;
                continue;
            }

            var document = await BuildAsync(sourcePath, content, hashes, cancellationToken).ConfigureAwait(false);
            await store.ReplaceAsync(document, cancellationToken).ConfigureAwait(false);
            ingested++;
            chunkCount += document.Chunks.Count;
            LogIngested(sourcePath, document.Chunks.Count);
        }

        if (prune)
        {
            foreach (var sourcePath in stored.Keys.Except(files.Select(f => f.SourcePath), StringComparer.Ordinal))
            {
                await store.DeleteAsync(sourcePath, cancellationToken).ConfigureAwait(false);
                removed++;
                LogRemoved(sourcePath);
            }
        }

        return new IngestionResult(ingested, unchanged, removed, chunkCount);
    }

    private async Task<RagDocument> BuildAsync(
        string sourcePath, byte[] content, DocumentHashes hashes, CancellationToken cancellationToken)
    {
        var fallbackTitle = Path.GetFileNameWithoutExtension(sourcePath);
        var parsed = sourcePath.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)
            ? PdfDocumentParser.Parse(content, fallbackTitle)
            : MarkdownDocumentParser.Parse(Encoding.UTF8.GetString(content), fallbackTitle);
        var chunks = Chunker.Split(parsed.Blocks, chunking.Value);
        if (chunks.Count == 0)
        {
            LogNoText(sourcePath);
        }

        // Title and section go into the embedded text: a chunk alone often does not say what product it is about.
        var inputs = chunks.Select(c => string.Join('\n', new[] { parsed.Metadata.Title, c.Section, string.Empty, c.Content }
            .Where(line => line is not null))).ToList();
        var vectors = await embeddings.EmbedDocumentsAsync(inputs, cancellationToken).ConfigureAwait(false);

        var metadata = parsed.Metadata;
        var document = new RagDocument
        {
            SourcePath = sourcePath,
            Title = Truncate(metadata.Title, 300),
            Number = metadata.Number,
            Revision = metadata.Revision,
            Type = metadata.Type,
            State = metadata.State,
            ContentHash = hashes.ContentHash,
            PipelineHash = hashes.PipelineHash,
        };
        foreach (var part in metadata.Parts.Distinct(StringComparer.Ordinal))
        {
            document.Parts.Add(new RagDocumentPart { PartNumber = part });
        }

        for (var i = 0; i < chunks.Count; i++)
        {
            document.Chunks.Add(new RagChunk
            {
                Ordinal = i,
                Section = chunks[i].Section is { } section ? Truncate(section, 500) : null,
                PageStart = chunks[i].PageStart,
                PageEnd = chunks[i].PageEnd,
                Content = chunks[i].Content,
                EmbeddingModel = embeddings.Model,
                Embedding = new SqlVector<float>(vectors[i]),
            });
        }

        return document;
    }

    private string PipelineHash() => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
        $"{PipelineVersion}|{chunking.Value.MaxTokens}|{chunking.Value.OverlapTokens}|{embeddings.Model}")));

    private static string Truncate(string value, int length) => value.Length <= length ? value : value[..length];

    [LoggerMessage(LogLevel.Information, "Ingested {SourcePath}: {Chunks} chunks")]
    private partial void LogIngested(string sourcePath, int chunks);

    [LoggerMessage(LogLevel.Information, "Removed {SourcePath}: the file no longer exists")]
    private partial void LogRemoved(string sourcePath);

    [LoggerMessage(LogLevel.Warning, "No text found in {SourcePath}")]
    private partial void LogNoText(string sourcePath);
}
