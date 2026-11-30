using EngineeringKnowledgeAgent.PlmApi.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EngineeringKnowledgeAgent.PlmApi.Data.Configurations;

internal sealed class PartConfiguration : IEntityTypeConfiguration<Part>
{
    public void Configure(EntityTypeBuilder<Part> builder)
    {
        builder.Property(p => p.Number).HasMaxLength(32);
        builder.Property(p => p.Revision).HasMaxLength(8);
        builder.Property(p => p.Name).HasMaxLength(200);
        builder.Property(p => p.Description).HasMaxLength(2000);
        builder.Property(p => p.UnitOfMeasure).HasMaxLength(8);
        builder.Property(p => p.Material).HasMaxLength(100);

        builder.HasIndex(p => new { p.Number, p.Revision }).IsUnique();
        builder.HasIndex(p => p.Name);

        builder.HasMany(p => p.Documents)
            .WithMany(d => d.Parts)
            .UsingEntity(j => j.ToTable("PartDocuments"));

        builder.HasMany(p => p.ChangeRequests)
            .WithMany(cr => cr.AffectedParts)
            .UsingEntity(j => j.ToTable("ChangeRequestAffectedParts"));
    }
}
