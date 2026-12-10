using EngineeringKnowledgeAgent.Rag.Embeddings;
using EngineeringKnowledgeAgent.Rag.Search;
using EngineeringKnowledgeAgent.Rag.Storage;
using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EngineeringKnowledgeAgent.Rag.Tests;

/// <summary>
/// Search against a real SQL Server. The fake query embedding has equal components, so a stored
/// vector is the closer to it the more of its components are set.
/// </summary>
public sealed class DocumentSearchTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string Model = "model-a";

    private readonly FakeEmbeddingGenerator _generator = new(RagDbContext.VectorDimensions);
    private RagDbContext _db = null!;
    private DocumentSearch _search = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _db = new RagDbContext(await sqlServer.CreateDatabaseAsync(Token));
        var store = new SqlServerChunkStore(_db);
        var embeddings = new EmbeddingService(
            _generator, Options.Create(new EmbeddingOptions { Model = Model, Dimensions = RagDbContext.VectorDimensions }));
        _search = new DocumentSearch(embeddings, store);

        await store.ReplaceAsync(Document("seal.md", "DOC-1", "Procedure", ["PUR-30088"], Chunk("seal", 900)), Token);
        await store.ReplaceAsync(Document("pump.md", "DOC-2", "Manual", ["ASM-10002", "PUR-30088"], Chunk("pump", 500)), Token);
        await store.ReplaceAsync(Document("handbook.pdf", null, null, [], Chunk("handbook", 700, page: 12)), Token);
        await store.ReplaceAsync(Document("old.md", "DOC-3", "Manual", [], Chunk("other model", 1024, model: "model-b")), Token);
    }

    public async ValueTask DisposeAsync()
    {
        _generator.Dispose();
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task Returns_the_nearest_chunks_of_the_current_model_with_citations()
    {
        var results = await _search.SearchAsync("seal?", cancellationToken: Token);

        Assert.Equal(["seal", "handbook", "pump"], results.Select(r => r.Content));
        Assert.True(results[0].Distance < results[1].Distance);
        Assert.Equal(
            new Citation("seal.md", "Title of seal.md") { DocumentNumber = "DOC-1", Revision = "A", Section = "Safety" },
            results[0].Citation);
        Assert.Equal(12, results[1].Citation.PageStart);
        var chunkId = await _db.Chunks.Where(c => c.Content == "seal").Select(c => c.Id).SingleAsync(Token);
        Assert.Equal(chunkId, results[0].ChunkId);
    }

    [Fact]
    public async Task Filters_by_part_document_number_and_type()
    {
        async Task<IEnumerable<string>> FindAsync(SearchFilter filter) =>
            (await _search.SearchAsync("seal?", filter, cancellationToken: Token)).Select(r => r.Content);

        Assert.Equal(["seal", "pump"], await FindAsync(new() { PartNumbers = ["PUR-30088", "MFG-99999"] }));
        Assert.Equal(["pump"], await FindAsync(new() { PartNumbers = ["PUR-30088"], DocumentType = "Manual" }));
        Assert.Equal(["pump"], await FindAsync(new() { DocumentNumber = "DOC-2" }));
        Assert.Empty(await FindAsync(new() { PartNumbers = ["MFG-99999"] }));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(2, 2)]
    [InlineData(1000, 3)]
    public async Task Limits_the_number_of_results(int top, int expected) =>
        Assert.Equal(expected, (await _search.SearchAsync("seal?", top: top, cancellationToken: Token)).Count);

    private static RagDocument Document(string path, string? number, string? type, string[] parts, RagChunk chunk)
    {
        var document = new RagDocument
        {
            SourcePath = path,
            Title = $"Title of {path}",
            Number = number,
            Revision = number is null ? null : "A",
            Type = type,
            ContentHash = "content",
            PipelineHash = "pipeline",
        };
        foreach (var part in parts)
        {
            document.Parts.Add(new RagDocumentPart { PartNumber = part });
        }

        document.Chunks.Add(chunk);
        return document;
    }

    private static RagChunk Chunk(string content, int setComponents, int? page = null, string model = Model) => new()
    {
        Content = content,
        Section = "Safety",
        PageStart = page,
        PageEnd = page,
        EmbeddingModel = model,
        Embedding = new SqlVector<float>(
            Enumerable.Range(0, RagDbContext.VectorDimensions).Select(i => i < setComponents ? 1f : 0f).ToArray()),
    };
}
