using EngineeringKnowledgeAgent.Rag.Chunking;
using EngineeringKnowledgeAgent.Rag.Embeddings;
using EngineeringKnowledgeAgent.Rag.Ingestion;
using EngineeringKnowledgeAgent.Rag.Storage;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Testcontainers.MsSql;

namespace EngineeringKnowledgeAgent.Rag.Tests;

/// <summary>The pipeline against a real SQL Server; only the embedding model is faked.</summary>
public sealed class IngestionPipelineTests : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest").Build();
    private readonly string _folder = Directory.CreateTempSubdirectory("rag-tests-").FullName;
    private readonly FakeEmbeddingGenerator _generator = new(RagDbContext.VectorDimensions);
    private DbContextOptions<RagDbContext> _options = null!;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        var builder = new DbContextOptionsBuilder<RagDbContext>();
        RagDbContext.Configure(
            builder, new SqlConnectionStringBuilder(_container.GetConnectionString()) { InitialCatalog = "rag_tests" }.ConnectionString);
        _options = builder.Options;
        await using var db = new RagDbContext(_options);
        await db.Database.MigrateAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        _generator.Dispose();
        Directory.Delete(_folder, recursive: true);
        await _container.DisposeAsync();
    }

    [Fact]
    public async Task Ingestion_is_idempotent_and_follows_changes()
    {
        var token = TestContext.Current.CancellationToken;
        var seal = Path.Combine(_folder, "synthetic", "seal.md");
        Directory.CreateDirectory(Path.GetDirectoryName(seal)!);
        await File.WriteAllTextAsync(seal, "---\nnumber: DOC-1\nparts: [PUR-30088]\n---\n# Seal\n\n## Safety\n\nIsolate the pump.", token);
        await File.WriteAllTextAsync(Path.Combine(_folder, "torques.md"), "# Torques\n\nM12: 85 Nm.", token);

        Assert.Equal(new IngestionResult(2, 0, 0, 2), await RunAsync("model-a"));
        var embedded = _generator.Inputs.Count;
        Assert.Contains("Seal\nSafety\n\nIsolate the pump.", _generator.Inputs);

        // Nothing changed: nothing is embedded again.
        Assert.Equal(new IngestionResult(0, 2, 0, 0), await RunAsync("model-a"));
        Assert.Equal(embedded, _generator.Inputs.Count);

        // One file changed: only that one is replaced.
        await File.AppendAllTextAsync(seal, "\n\nWait until it is cold.", token);
        Assert.Equal(new IngestionResult(1, 1, 0, 1), await RunAsync("model-a"));

        // Another model: everything is embedded again.
        Assert.Equal(new IngestionResult(2, 0, 0, 2), await RunAsync("model-b"));

        // A deleted file stays unless pruning is requested.
        File.Delete(Path.Combine(_folder, "torques.md"));
        Assert.Equal(new IngestionResult(0, 1, 0, 0), await RunAsync("model-b"));
        Assert.Equal(new IngestionResult(0, 1, 1, 0), await RunAsync("model-b", prune: true));

        await using var db = new RagDbContext(_options);
        var document = await db.Documents.Include(d => d.Parts).Include(d => d.Chunks).SingleAsync(token);
        Assert.Equal("synthetic/seal.md", document.SourcePath);
        Assert.Equal("DOC-1", document.Number);
        Assert.Equal("PUR-30088", Assert.Single(document.Parts).PartNumber);
        var chunk = Assert.Single(document.Chunks);
        Assert.Equal("model-b", chunk.EmbeddingModel);
        Assert.Equal("Safety", chunk.Section);
        Assert.Equal(RagDbContext.VectorDimensions, chunk.Embedding.Length);
    }

    private async Task<IngestionResult> RunAsync(string model, bool prune = false)
    {
        await using var db = new RagDbContext(_options);
        var embeddings = new EmbeddingService(
            _generator, Options.Create(new EmbeddingOptions { Model = model, Dimensions = RagDbContext.VectorDimensions }));
        var pipeline = new IngestionPipeline(
            embeddings, new SqlServerChunkStore(db), Options.Create(new ChunkingOptions()), NullLogger<IngestionPipeline>.Instance);
        return await pipeline.RunAsync(_folder, prune, TestContext.Current.CancellationToken);
    }
}
