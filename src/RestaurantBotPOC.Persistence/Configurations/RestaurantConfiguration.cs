using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestaurantBotPOC.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Database configuration for the Restaurant entity.
/// </summary>
public class RestaurantConfiguration : IEntityTypeConfiguration<Restaurant>
{
    public void Configure(EntityTypeBuilder<Restaurant> builder)
    {
        builder.ToTable("Restaurants");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(r => r.PhoneNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(r => r.Email)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(r => r.Website)
            .HasMaxLength(200);

        builder.Property(r => r.AddressLine1)
            .HasMaxLength(150);

        builder.Property(r => r.AddressLine2)
            .HasMaxLength(150);

        builder.Property(r => r.City)
            .HasMaxLength(50);

        builder.Property(r => r.State)
            .HasMaxLength(50);

        builder.Property(r => r.PostalCode)
            .HasMaxLength(20);

        builder.Property(r => r.Country)
            .HasMaxLength(50);

        builder.Property(r => r.LogoUrl)
            .HasMaxLength(500);

        builder.Property(r => r.BannerUrl)
            .HasMaxLength(500);

        builder.Property(r => r.BusinessHoursJson)
            .HasMaxLength(2000);

        builder.Property(r => r.TaxPercentage)
            .HasColumnType("decimal(18,2)");

        builder.Property(r => r.Currency)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(r => r.TimeZone)
            .HasMaxLength(100);

        builder.Property(r => r.IsOpen)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(r => r.ClosedMessage)
            .HasMaxLength(500);

        // Unique constraint on Restaurant Name
        builder.HasIndex(r => r.Name)
            .IsUnique();

        // One-to-many relationship with Users
        builder.HasMany(r => r.Users)
            .WithOne(u => u.Restaurant)
            .HasForeignKey(u => u.RestaurantId)
            .OnDelete(DeleteBehavior.SetNull);

        // Apply soft delete query filter
        builder.HasQueryFilter(r => !r.IsDeleted);
    }
}
