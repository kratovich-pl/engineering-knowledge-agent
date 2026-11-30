using EngineeringKnowledgeAgent.PlmApi.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Testcontainers.MsSql;

[assembly: AssemblyFixture(typeof(EngineeringKnowledgeAgent.PlmApi.Tests.Data.SqlServerFixture))]

namespace EngineeringKnowledgeAgent.PlmApi.Tests.Data;

/// <summary>
/// One SQL Server container per test run (same image as docker-compose.yml).
/// Each test gets its own freshly migrated database, so tests stay independent.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest").Build();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    /// <summary>Creates a new empty database, applies all migrations and returns a context for it.</summary>
    public async Task<PlmDbContext> CreateMigratedContextAsync(CancellationToken cancellationToken)
    {
        var connectionString = new SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = $"plm_test_{Guid.NewGuid():N}",
        }.ConnectionString;

        var context = CreateContext(connectionString);
        await context.Database.MigrateAsync(cancellationToken);
        return context;
    }

    public static PlmDbContext CreateContext(string connectionString) =>
        new(new DbContextOptionsBuilder<PlmDbContext>().UseSqlServer(connectionString).Options);
}
