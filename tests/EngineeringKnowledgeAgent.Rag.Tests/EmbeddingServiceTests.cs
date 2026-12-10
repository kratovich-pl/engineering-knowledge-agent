using EngineeringKnowledgeAgent.Rag.Embeddings;
using Microsoft.Extensions.Options;

namespace EngineeringKnowledgeAgent.Rag.Tests;

public class EmbeddingServiceTests
{
    private static readonly IOptions<EmbeddingOptions> Settings =
        Options.Create(new EmbeddingOptions { Model = "test", Dimensions = 4, QueryInstruction = "Find passages" });

    [Fact]
    public async Task Queries_get_the_instruction_and_documents_do_not()
    {
        using var generator = new FakeEmbeddingGenerator(4);
        var service = new EmbeddingService(generator, Settings);

        await service.EmbedDocumentsAsync(["The seal is SiC."], TestContext.Current.CancellationToken);
        await service.EmbedQueryAsync("Which seal?", TestContext.Current.CancellationToken);

        Assert.Equal(["The seal is SiC.", "Instruct: Find passages\nQuery: Which seal?"], generator.Inputs);
    }

    [Fact]
    public async Task Fails_when_the_model_returns_another_dimension()
    {
        using var generator = new FakeEmbeddingGenerator(3);
        var service = new EmbeddingService(generator, Settings);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.EmbedQueryAsync("Which seal?", TestContext.Current.CancellationToken));
    }
}
