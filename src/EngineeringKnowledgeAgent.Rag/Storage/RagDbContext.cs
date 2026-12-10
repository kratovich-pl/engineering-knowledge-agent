using Microsoft.EntityFrameworkCore;

namespace EngineeringKnowledgeAgent.Rag.Storage;

/// <summary>Chunk store in its own <c>rag</c> schema, next to the PLM data (ADR 0001).</summary>
public class RagDbContext(DbContextOptions<RagDbContext> options) : DbContext(options)
{
    public const string Schema = "rag";

    /// <summary>Fixed by the column type; changing it needs a migration and re-ingestion.</summary>
    public const int VectorDimensions = 1024;

    public DbSet<RagDocument> Documents => Set<RagDocument>();

    public DbSet<RagChunk> Chunks => Set<RagChunk>();

    public static void Configure(DbContextOptionsBuilder builder, string? connectionString)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // Own migrations history table, so the PLM and RAG migrations do not see each other.
        builder.UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", Schema));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<RagDocument>(document =>
        {
            document.ToTable("Documents");
            document.Property(d => d.SourcePath).HasMaxLength(500);
            document.Property(d => d.Title).HasMaxLength(300);
            document.Property(d => d.Number).HasMaxLength(32);
            document.Property(d => d.Revision).HasMaxLength(8);
            document.Property(d => d.Type).HasMaxLength(32);
            document.Property(d => d.State).HasMaxLength(16);
            document.Property(d => d.ContentHash).HasMaxLength(64);
            document.Property(d => d.PipelineHash).HasMaxLength(64);
            document.HasIndex(d => d.SourcePath).IsUnique();
            document.HasMany(d => d.Parts).WithOne().HasForeignKey(p => p.DocumentId);
        });

        modelBuilder.Entity<RagDocumentPart>(part =>
        {
            part.ToTable("DocumentParts");
            part.HasKey(p => new { p.DocumentId, p.PartNumber });
            part.Property(p => p.PartNumber).HasMaxLength(32);
            part.HasIndex(p => p.PartNumber);
        });

        modelBuilder.Entity<RagChunk>(chunk =>
        {
            chunk.ToTable("Chunks");
            chunk.Property(c => c.Section).HasMaxLength(500);
            chunk.Property(c => c.EmbeddingModel).HasMaxLength(100);
            chunk.Property(c => c.Embedding).HasColumnType($"vector({VectorDimensions})");
            chunk.HasIndex(c => new { c.DocumentId, c.Ordinal }).IsUnique();
        });
    }
}
