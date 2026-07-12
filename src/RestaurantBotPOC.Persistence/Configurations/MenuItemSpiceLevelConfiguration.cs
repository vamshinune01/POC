using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestaurantBotPOC.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Database configuration for the MenuItemSpiceLevel entity.
/// </summary>
public class MenuItemSpiceLevelConfiguration : IEntityTypeConfiguration<MenuItemSpiceLevel>
{
    public void Configure(EntityTypeBuilder<MenuItemSpiceLevel> builder)
    {
        builder.ToTable("MenuItemSpiceLevels");

        builder.HasKey(ms => ms.Id);

        // Many-to-many relationship mappings
        builder.HasOne(ms => ms.MenuItem)
            .WithMany(m => m.MenuItemSpiceLevels)
            .HasForeignKey(ms => ms.MenuItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ms => ms.SpiceLevel)
            .WithMany(s => s.MenuItemSpiceLevels)
            .HasForeignKey(ms => ms.SpiceLevelId)
            .OnDelete(DeleteBehavior.Restrict);

        // Unique constraint to prevent duplicate links
        builder.HasIndex(ms => new { ms.MenuItemId, ms.SpiceLevelId })
            .IsUnique();
    }
}
