using EngineeringKnowledgeAgent.PlmApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace EngineeringKnowledgeAgent.PlmApi.Data;

public class PlmDbContext(DbContextOptions<PlmDbContext> options) : DbContext(options)
{
    public DbSet<Part> Parts => Set<Part>();

    public DbSet<BomLine> BomLines => Set<BomLine>();

    public DbSet<Document> Documents => Set<Document>();

    public DbSet<ChangeRequest> ChangeRequests => Set<ChangeRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PlmDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);

        // Enums as readable strings: easier to query by hand and stable if members are reordered.
        configurationBuilder.Properties<LifecycleState>().HaveConversion<string>().HaveMaxLength(16);
        configurationBuilder.Properties<PartType>().HaveConversion<string>().HaveMaxLength(16);
        configurationBuilder.Properties<DocumentType>().HaveConversion<string>().HaveMaxLength(16);
        configurationBuilder.Properties<ChangeRequestStatus>().HaveConversion<string>().HaveMaxLength(16);
        configurationBuilder.Properties<ChangeRequestPriority>().HaveConversion<string>().HaveMaxLength(16);
    }
}
