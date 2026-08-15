using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestaurantBotPOC.Platform.Core.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Entity Framework Core mapping configuration for WorkflowDefinition entity.
/// </summary>
public class WorkflowDefinitionConfiguration : IEntityTypeConfiguration<WorkflowDefinition>
{
    public void Configure(EntityTypeBuilder<WorkflowDefinition> builder)
    {
        builder.ToTable("WorkflowDefinitions", schema: "platform");

        builder.HasKey(w => w.Id);

        builder.Property(w => w.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(w => w.IndustryId)
            .HasMaxLength(50);

        builder.Property(w => w.TriggerType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(w => w.DefinitionJson)
            .IsRequired()
            .HasColumnType("jsonb");

        builder.HasIndex(w => new { w.Name, w.Version }).IsUnique();
    }
}
