using EngineeringKnowledgeAgent.PlmApi.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EngineeringKnowledgeAgent.PlmApi.Data.Configurations;

internal sealed class BomLineConfiguration : IEntityTypeConfiguration<BomLine>
{
    public void Configure(EntityTypeBuilder<BomLine> builder)
    {
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_BomLines_Quantity_Positive", "[Quantity] > 0");
            // Direct self-reference only; longer cycles (A -> B -> A) are rejected by the
            // write path, since a check constraint cannot see other rows.
            t.HasCheckConstraint("CK_BomLines_NoSelfReference", "[ParentPartId] <> [ChildPartId]");
        });

        builder.Property(b => b.Quantity).HasPrecision(18, 4);
        builder.Property(b => b.ReferenceDesignator).HasMaxLength(200);

        // Restrict, not cascade: a part that is used in a BOM must not silently disappear
        // from its parents. SQL Server also forbids two cascade paths into one table.
        builder.HasOne(b => b.Parent)
            .WithMany(p => p.BomLines)
            .HasForeignKey(b => b.ParentPartId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Child)
            .WithMany(p => p.UsedIn)
            .HasForeignKey(b => b.ChildPartId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(b => new { b.ParentPartId, b.FindNumber }).IsUnique();
        builder.HasIndex(b => b.ChildPartId); // where-used lookups
    }
}
