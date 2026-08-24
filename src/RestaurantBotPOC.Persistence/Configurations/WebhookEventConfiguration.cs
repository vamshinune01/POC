using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestaurantBotPOC.Platform.Core.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Entity Framework Core mapping configuration for WebhookEvent entity.
/// </summary>
public class WebhookEventConfiguration : IEntityTypeConfiguration<WebhookEvent>
{
    public void Configure(EntityTypeBuilder<WebhookEvent> builder)
    {
        builder.ToTable("WebhookEvents", schema: "platform");

        builder.HasKey(w => w.Id);

        builder.Property(w => w.IntegrationType)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(w => w.Provider)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(w => w.ProviderEventId)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(w => w.EventType)
            .HasMaxLength(200);

        // The actual idempotency enforcement: a duplicate delivery of the same provider event
        // fails this constraint rather than being processed twice.
        builder.HasIndex(w => new { w.Provider, w.ProviderEventId }).IsUnique();
    }
}
