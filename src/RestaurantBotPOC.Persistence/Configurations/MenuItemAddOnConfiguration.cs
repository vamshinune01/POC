using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestaurantBotPOC.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Database configuration for the MenuItemAddOn entity.
/// </summary>
public class MenuItemAddOnConfiguration : IEntityTypeConfiguration<MenuItemAddOn>
{
    public void Configure(EntityTypeBuilder<MenuItemAddOn> builder)
    {
        builder.ToTable("MenuItemAddOns");

        builder.HasKey(ma => ma.Id);

        // Many-to-many relationship mappings
        builder.HasOne(ma => ma.MenuItem)
            .WithMany(m => m.MenuItemAddOns)
            .HasForeignKey(ma => ma.MenuItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ma => ma.AddOn)
            .WithMany(a => a.MenuItemAddOns)
            .HasForeignKey(ma => ma.AddOnId)
            .OnDelete(DeleteBehavior.Restrict);

        // Unique index to prevent duplicate mappings
        builder.HasIndex(ma => new { ma.MenuItemId, ma.AddOnId })
            .IsUnique();
    }
}
