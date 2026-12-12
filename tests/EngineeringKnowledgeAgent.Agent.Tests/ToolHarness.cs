using System.Text.Json;
using EngineeringKnowledgeAgent.Agent.Plm;
using EngineeringKnowledgeAgent.Agent.Tools;
using EngineeringKnowledgeAgent.Rag.Embeddings;
using EngineeringKnowledgeAgent.Rag.Search;
using EngineeringKnowledgeAgent.Rag.Storage;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EngineeringKnowledgeAgent.Agent.Tests;

/// <summary>The agent tools over a given PLM client and a fake document store.</summary>
internal sealed class ToolHarness : IDisposable
{
    private readonly ServiceProvider _services;
    private readonly FakeEmbeddingGenerator _generator = new();

    public ToolHarness(Func<HttpClient> plm)
    {
        var services = new ServiceCollection();
        services.AddTransient(_ => new PlmClient(plm()));
        services.AddSingleton<IChunkStore>(Store);
        services.AddSingleton(new EmbeddingService(_generator, Options.Create(new EmbeddingOptions { Model = "test", Dimensions = 1 })));
        services.AddScoped<DocumentSearch>();
        _services = services.BuildServiceProvider();
        Tools = new AgentTools(
            _services.GetRequiredService<IServiceScopeFactory>(), new ChangeRequestAuthor("tester@example.com"));
    }

    public FakeChunkStore Store { get; } = new();

    public AgentTools Tools { get; }

    public async Task<JsonElement> InvokeAsync(string tool, params (string Name, object? Value)[] arguments)
    {
        var function = Tools.Create().OfType<AIFunction>().Single(f => f.Name == tool);
        var result = await function.InvokeAsync(
            new AIFunctionArguments(arguments.ToDictionary(a => a.Name, a => a.Value)), TestContext.Current.CancellationToken);
        return Assert.IsType<JsonElement>(result);
    }

    public void Dispose()
    {
        _services.Dispose();
        _generator.Dispose();
    }
}
