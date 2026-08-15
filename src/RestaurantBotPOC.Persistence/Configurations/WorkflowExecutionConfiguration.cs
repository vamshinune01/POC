using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestaurantBotPOC.Platform.Core.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Entity Framework Core mapping configuration for WorkflowExecution entity.
/// </summary>
public class WorkflowExecutionConfiguration : IEntityTypeConfiguration<WorkflowExecution>
{
    public void Configure(EntityTypeBuilder<WorkflowExecution> builder)
    {
        builder.ToTable("WorkflowExecutions", schema: "platform");

        builder.HasKey(w => w.Id);

        builder.Property(w => w.TriggerType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(w => w.TriggerContextJson)
            .HasColumnType("jsonb");

        builder.Property(w => w.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(w => w.ExecutionLogJson)
            .HasColumnType("jsonb");

        builder.HasIndex(w => new { w.TenantId, w.WorkflowDefinitionId, w.StartedAt });
    }
}
