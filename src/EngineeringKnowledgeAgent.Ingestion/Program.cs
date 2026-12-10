using EngineeringKnowledgeAgent.Rag.Chunking;
using EngineeringKnowledgeAgent.Rag.Embeddings;
using EngineeringKnowledgeAgent.Rag.Ingestion;
using EngineeringKnowledgeAgent.Rag.Search;
using EngineeringKnowledgeAgent.Rag.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OllamaSharp;

const string Usage = """
    Usage:
      [folder] [--prune]                                   ingest a folder (default: corpus)
      search "question" [--part NUMBER]... [--top COUNT]   try a search over the ingested documents
    """;

var searching = args.Length > 0 && args[0] == "search";
var prune = false;
var top = DocumentSearch.DefaultTop;
var parts = new List<string>();
var positional = new List<string>();
for (var i = searching ? 1 : 0; i < args.Length; i++)
{
    if (!searching && args[i] == "--prune")
    {
        prune = true;
    }
    else if (searching && args[i] == "--part" && i + 1 < args.Length)
    {
        parts.Add(args[++i]);
    }
    else if (searching && args[i] == "--top" && i + 1 < args.Length && int.TryParse(args[i + 1], out top))
    {
        i++;
    }
    else if (!args[i].StartsWith('-'))
    {
        positional.Add(args[i]);
    }
    else
    {
        await Console.Error.WriteLineAsync(Usage);
        return 1;
    }
}

if (positional.Count > 1 || (searching && positional.Count == 0))
{
    await Console.Error.WriteLineAsync(Usage);
    return 1;
}

var corpus = Path.GetFullPath(positional.Count > 0 && !searching ? positional[0] : "corpus");
if (!searching && !Directory.Exists(corpus))
{
    await Console.Error.WriteLineAsync($"Folder not found: {corpus}");
    return 1;
}

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { ContentRootPath = AppContext.BaseDirectory });
builder.Configuration.AddUserSecrets<Program>().AddEnvironmentVariables();

var connectionString = builder.Configuration.GetConnectionString("Rag");
if (string.IsNullOrEmpty(connectionString))
{
    await Console.Error.WriteLineAsync("Connection string 'Rag' is missing (user secrets or ConnectionStrings__Rag).");
    return 1;
}

builder.Services.Configure<ChunkingOptions>(builder.Configuration.GetSection(ChunkingOptions.SectionName));
builder.Services.AddOptions<EmbeddingOptions>()
    .Bind(builder.Configuration.GetSection(EmbeddingOptions.SectionName))
    .Validate(o => o.Provider == "Ollama", "Rag:Embeddings:Provider must be 'Ollama'.")
    .Validate(o => Uri.IsWellFormedUriString(o.Endpoint, UriKind.Absolute), "Rag:Embeddings:Endpoint must be a URL.")
    .Validate(o => !string.IsNullOrWhiteSpace(o.Model), "Rag:Embeddings:Model is required.")
    .Validate(o => o.Dimensions == RagDbContext.VectorDimensions, $"Rag:Embeddings:Dimensions must be {RagDbContext.VectorDimensions}.");
builder.Services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(services =>
{
    var options = services.GetRequiredService<IOptions<EmbeddingOptions>>().Value;
    return new OllamaApiClient(new Uri(options.Endpoint), options.Model);
});
builder.Services.AddDbContext<RagDbContext>(options => RagDbContext.Configure(options, connectionString));
builder.Services.AddScoped<IChunkStore, SqlServerChunkStore>();
builder.Services.AddSingleton<EmbeddingService>();
builder.Services.AddScoped<IngestionPipeline>();
builder.Services.AddScoped<DocumentSearch>();

using var host = builder.Build();
using var scope = host.Services.CreateScope();

await scope.ServiceProvider.GetRequiredService<RagDbContext>().Database.MigrateAsync();

if (searching)
{
    var results = await scope.ServiceProvider.GetRequiredService<DocumentSearch>()
        .SearchAsync(positional[0], new SearchFilter { PartNumbers = parts }, top);
    foreach (var (_, content, distance, citation) in results)
    {
        var page = citation.PageStart is null ? null
            : citation.PageStart == citation.PageEnd ? $", page {citation.PageStart}"
            : $", pages {citation.PageStart}-{citation.PageEnd}";
        Console.WriteLine($"{distance:0.000}  {citation.SourcePath}{(citation.Section is null ? null : $" § {citation.Section}")}{page}");
        var preview = content.ReplaceLineEndings(" ");
        Console.WriteLine($"       {preview[..Math.Min(preview.Length, 160)]}");
    }

    return 0;
}

var started = TimeProvider.System.GetTimestamp();
var result = await scope.ServiceProvider.GetRequiredService<IngestionPipeline>().RunAsync(corpus, prune);
Console.WriteLine(
    $"Done in {TimeProvider.System.GetElapsedTime(started).TotalSeconds:0} s: {result.Ingested} ingested ({result.Chunks} chunks), "
    + $"{result.Unchanged} unchanged, {result.Removed} removed.");
return 0;
