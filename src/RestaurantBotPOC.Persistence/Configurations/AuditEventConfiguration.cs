using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestaurantBotPOC.Platform.Core.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Entity Framework Core mapping configuration for AuditEvent entity.
/// </summary>
public class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> builder)
    {
        builder.ToTable("AuditEvents", schema: "platform");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.ActorType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(e => e.Action)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(e => e.EntityType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(e => e.DetailsJson)
            .HasColumnType("jsonb");

        builder.Property(e => e.CorrelationId)
            .HasMaxLength(100);

        builder.HasIndex(e => new { e.TenantId, e.EntityType, e.EntityId, e.Timestamp });
    }
}
