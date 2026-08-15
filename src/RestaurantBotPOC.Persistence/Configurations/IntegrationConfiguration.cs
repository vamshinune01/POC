using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestaurantBotPOC.Platform.Core.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Entity Framework Core mapping configuration for Integration entity.
/// </summary>
public class IntegrationConfiguration : IEntityTypeConfiguration<Integration>
{
    public void Configure(EntityTypeBuilder<Integration> builder)
    {
        builder.ToTable("Integrations", schema: "platform");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Type)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(i => i.Provider)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(i => i.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(i => i.CredentialReference)
            .HasMaxLength(500);

        builder.Property(i => i.SettingsJson)
            .HasColumnType("jsonb");

        // One active integration config per tenant per category - switching providers updates
        // this row rather than adding a new one.
        builder.HasIndex(i => new { i.TenantId, i.Type }).IsUnique();
    }
}
