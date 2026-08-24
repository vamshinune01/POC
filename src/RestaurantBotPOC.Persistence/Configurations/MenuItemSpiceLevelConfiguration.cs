using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Restaurant.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Database configuration for the MenuItemSpiceLevel entity.
/// </summary>
public class MenuItemSpiceLevelConfiguration : IEntityTypeConfiguration<MenuItemSpiceLevel>
{
    public void Configure(EntityTypeBuilder<MenuItemSpiceLevel> builder)
    {
        builder.ToTable("MenuItemSpiceLevels", schema: "restaurant");

        builder.HasKey(ms => ms.Id);

        // Many-to-many relationship mappings
        // .IsRequired(false) acknowledges that MenuItem has a global tenant query filter,
        // preventing EF Core from emitting a relationship-filter conflict warning.
        builder.HasOne(ms => ms.MenuItem)
            .WithMany(m => m.MenuItemSpiceLevels)
            .HasForeignKey(ms => ms.MenuItemId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired(false);

        builder.HasOne(ms => ms.SpiceLevel)
            .WithMany(s => s.MenuItemSpiceLevels)
            .HasForeignKey(ms => ms.SpiceLevelId)
            .OnDelete(DeleteBehavior.Restrict);

        // Unique constraint to prevent duplicate links
        builder.HasIndex(ms => new { ms.MenuItemId, ms.SpiceLevelId })
            .IsUnique();
    }
}
