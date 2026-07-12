using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestaurantBotPOC.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Database configuration for the AddOn entity.
/// </summary>
public class AddOnConfiguration : IEntityTypeConfiguration<AddOn>
{
    public void Configure(EntityTypeBuilder<AddOn> builder)
    {
        builder.ToTable("AddOns");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.Description)
            .HasMaxLength(500);

        builder.Property(a => a.Price)
            .HasColumnType("decimal(18,2)");

        // Relationship to Restaurant
        builder.HasOne(a => a.Restaurant)
            .WithMany()
            .HasForeignKey(a => a.RestaurantId)
            .OnDelete(DeleteBehavior.Cascade);

        // Apply soft delete query filter
        builder.HasQueryFilter(a => !a.IsDeleted);
    }
}
