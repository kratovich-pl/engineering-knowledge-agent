using EngineeringKnowledgeAgent.Rag.Storage;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Testcontainers.MsSql;

[assembly: AssemblyFixture(typeof(EngineeringKnowledgeAgent.Rag.Tests.SqlServerFixture))]

namespace EngineeringKnowledgeAgent.Rag.Tests;

/// <summary>One SQL Server container per test run; each test gets its own freshly migrated database.</summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest").Build();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    public async Task<DbContextOptions<RagDbContext>> CreateDatabaseAsync(CancellationToken cancellationToken)
    {
        var builder = new DbContextOptionsBuilder<RagDbContext>();
        RagDbContext.Configure(builder, new SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = $"rag_test_{Guid.NewGuid():N}",
        }.ConnectionString);

        await using var db = new RagDbContext(builder.Options);
        await db.Database.MigrateAsync(cancellationToken);
        return builder.Options;
    }
}
