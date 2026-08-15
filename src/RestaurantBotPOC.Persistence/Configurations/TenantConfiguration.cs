using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Platform.Core.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Database configuration for the Tenant (merged Tenant) entity.
/// </summary>
public class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("Tenants");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(t => t.Slug)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(t => t.PhoneNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(t => t.Email)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(t => t.Website)
            .HasMaxLength(200);

        builder.Property(t => t.AddressLine1)
            .HasMaxLength(150);

        builder.Property(t => t.AddressLine2)
            .HasMaxLength(150);

        builder.Property(t => t.City)
            .HasMaxLength(50);

        builder.Property(t => t.State)
            .HasMaxLength(50);

        builder.Property(t => t.PostalCode)
            .HasMaxLength(20);

        builder.Property(t => t.Country)
            .HasMaxLength(50);

        builder.Property(t => t.LogoUrl)
            .HasMaxLength(500);

        builder.Property(t => t.BannerUrl)
            .HasMaxLength(500);

        builder.Property(t => t.BusinessHoursJson)
            .HasMaxLength(2000);

        builder.Property(t => t.CancellationWindowMinutes)
            .IsRequired()
            .HasDefaultValue(2);

        builder.Property(t => t.TaxPercentage)
            .HasColumnType("decimal(18,2)");

        builder.Property(t => t.Currency)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(t => t.TimeZone)
            .HasMaxLength(100);

        builder.Property(t => t.Status)
            .IsRequired()
            .HasMaxLength(20)
            .HasDefaultValue("Active");

        builder.Property(t => t.IndustryId)
            .IsRequired()
            .HasMaxLength(50)
            .HasDefaultValue(IndustryIds.Restaurant);

        builder.Property(t => t.IsOpen)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(t => t.ClosedMessage)
            .HasMaxLength(500);

        // Unique constraint on Tenant Name and Slug
        builder.HasIndex(t => t.Name).IsUnique();
        builder.HasIndex(t => t.Slug).IsUnique();

        // One-to-many relationship with Users
        builder.HasMany(t => t.TenantMemberships)
            .WithOne(m => m.Tenant)
            .HasForeignKey(m => m.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        // Apply soft delete query filter
        builder.HasQueryFilter(t => !t.IsDeleted);
    }
}
