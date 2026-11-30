using EngineeringKnowledgeAgent.PlmApi.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EngineeringKnowledgeAgent.PlmApi.Data.Configurations;

internal sealed class ChangeRequestConfiguration : IEntityTypeConfiguration<ChangeRequest>
{
    public void Configure(EntityTypeBuilder<ChangeRequest> builder)
    {
        builder.Property(cr => cr.Number).HasMaxLength(32);
        builder.Property(cr => cr.Title).HasMaxLength(200);
        builder.Property(cr => cr.Description).HasMaxLength(4000);
        builder.Property(cr => cr.RequestedBy).HasMaxLength(100);

        builder.HasIndex(cr => cr.Number).IsUnique();
        builder.HasIndex(cr => cr.Status);
    }
}
