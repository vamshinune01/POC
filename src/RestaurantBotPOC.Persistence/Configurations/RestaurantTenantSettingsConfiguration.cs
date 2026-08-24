using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Restaurant.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Database configuration for the RestaurantTenantSettings entity.
/// </summary>
public class RestaurantTenantSettingsConfiguration : IEntityTypeConfiguration<RestaurantTenantSettings>
{
    public void Configure(EntityTypeBuilder<RestaurantTenantSettings> builder)
    {
        builder.ToTable("RestaurantTenantSettings", schema: "restaurant");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.BusinessHoursJson)
            .HasMaxLength(2000);

        builder.Property(s => s.CancellationWindowMinutes)
            .IsRequired()
            .HasDefaultValue(2);

        builder.Property(s => s.TaxPercentage)
            .HasColumnType("decimal(18,2)");

        builder.Property(s => s.IsOpen)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(s => s.ClosedMessage)
            .HasMaxLength(500);

        // One-to-one: Tenant <-> RestaurantTenantSettings. No nav property back on Tenant -
        // Platform.Core must not depend on Restaurant-owned types.
        builder.HasOne(s => s.Tenant)
            .WithMany()
            .HasForeignKey(s => s.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(s => s.TenantId).IsUnique();

        // Tenant isolation + soft-delete filters are applied automatically by
        // RestaurantBotPOCDbContext.OnModelCreating for any entity with TenantId/IsDeleted.
    }
}
