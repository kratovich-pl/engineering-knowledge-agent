using EngineeringKnowledgeAgent.Rag.Chunking;
using EngineeringKnowledgeAgent.Rag.Embeddings;
using EngineeringKnowledgeAgent.Rag.Ingestion;
using EngineeringKnowledgeAgent.Rag.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OllamaSharp;

// Usage: ingestion [folder] [--prune]
var prune = args.Contains("--prune");
var folders = args.Where(a => a != "--prune").ToList();
if (folders.Count > 1 || folders.Any(f => f.StartsWith('-')))
{
    await Console.Error.WriteLineAsync("Usage: EngineeringKnowledgeAgent.Ingestion [folder] [--prune]");
    return 1;
}

var corpus = Path.GetFullPath(folders.Count > 0 ? folders[0] : "corpus");
if (!Directory.Exists(corpus))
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

using var host = builder.Build();
using var scope = host.Services.CreateScope();

await scope.ServiceProvider.GetRequiredService<RagDbContext>().Database.MigrateAsync();

var started = TimeProvider.System.GetTimestamp();
var result = await scope.ServiceProvider.GetRequiredService<IngestionPipeline>().RunAsync(corpus, prune);
Console.WriteLine(
    $"Done in {TimeProvider.System.GetElapsedTime(started).TotalSeconds:0} s: {result.Ingested} ingested ({result.Chunks} chunks), "
    + $"{result.Unchanged} unchanged, {result.Removed} removed.");
return 0;
