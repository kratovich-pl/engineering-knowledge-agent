using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EngineeringKnowledgeAgent.Rag.Storage;

/// <summary>Used by <c>dotnet ef</c> only; creating migrations does not connect to a database.</summary>
internal sealed class RagDbContextFactory : IDesignTimeDbContextFactory<RagDbContext>
{
    public RagDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<RagDbContext>();
        RagDbContext.Configure(builder, Environment.GetEnvironmentVariable("ConnectionStrings__Rag"));
        return new RagDbContext(builder.Options);
    }
}
