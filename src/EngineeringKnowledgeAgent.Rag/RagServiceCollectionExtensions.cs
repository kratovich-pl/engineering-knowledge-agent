using EngineeringKnowledgeAgent.Rag.Chunking;
using EngineeringKnowledgeAgent.Rag.Embeddings;
using EngineeringKnowledgeAgent.Rag.Ingestion;
using EngineeringKnowledgeAgent.Rag.Search;
using EngineeringKnowledgeAgent.Rag.Storage;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OllamaSharp;

namespace EngineeringKnowledgeAgent.Rag;

public static class RagServiceCollectionExtensions
{
    /// <summary>Registers ingestion and search, configured by the <c>Rag</c> section.</summary>
    public static IServiceCollection AddRag(this IServiceCollection services, IConfiguration configuration, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.Configure<ChunkingOptions>(configuration.GetSection(ChunkingOptions.SectionName));
        services.AddOptions<EmbeddingOptions>()
            .Bind(configuration.GetSection(EmbeddingOptions.SectionName))
            .Validate(o => o.Provider == "Ollama", "Rag:Embeddings:Provider must be 'Ollama'.")
            .Validate(o => Uri.IsWellFormedUriString(o.Endpoint, UriKind.Absolute), "Rag:Embeddings:Endpoint must be a URL.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.Model), "Rag:Embeddings:Model is required.")
            .Validate(o => o.Dimensions == RagDbContext.VectorDimensions, $"Rag:Embeddings:Dimensions must be {RagDbContext.VectorDimensions}.");
        services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(provider =>
        {
            var options = provider.GetRequiredService<IOptions<EmbeddingOptions>>().Value;
            IEmbeddingGenerator<string, Embedding<float>> generator =
                new OllamaApiClient(new Uri(options.Endpoint), options.Model);
            return generator.AsBuilder().UseOpenTelemetry(sourceName: DocumentSearch.SourceName).Build();
        });
        services.AddDbContext<RagDbContext>(options => RagDbContext.Configure(options, connectionString));
        services.AddScoped<IChunkStore, SqlServerChunkStore>();
        services.AddSingleton<EmbeddingService>();
        services.AddScoped<IngestionPipeline>();
        services.AddScoped<DocumentSearch>();
        return services;
    }
}
