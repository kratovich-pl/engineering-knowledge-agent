using EngineeringKnowledgeAgent.PlmApi.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EngineeringKnowledgeAgent.PlmApi.Data.Configurations;

internal sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.Property(d => d.Number).HasMaxLength(32);
        builder.Property(d => d.Revision).HasMaxLength(8);
        builder.Property(d => d.Title).HasMaxLength(300);
        builder.Property(d => d.SourcePath).HasMaxLength(500);

        builder.HasIndex(d => new { d.Number, d.Revision }).IsUnique();
    }
}
