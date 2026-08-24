using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Restaurant.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Database configuration for the MenuItemAddOn entity.
/// </summary>
public class MenuItemAddOnConfiguration : IEntityTypeConfiguration<MenuItemAddOn>
{
    public void Configure(EntityTypeBuilder<MenuItemAddOn> builder)
    {
        builder.ToTable("MenuItemAddOns", schema: "restaurant");

        builder.HasKey(ma => ma.Id);

        // Many-to-many relationship mappings
        // .IsRequired(false) acknowledges that MenuItem has a global tenant query filter,
        // preventing EF Core from emitting a relationship-filter conflict warning.
        builder.HasOne(ma => ma.MenuItem)
            .WithMany(m => m.MenuItemAddOns)
            .HasForeignKey(ma => ma.MenuItemId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired(false);

        // .IsRequired(false) acknowledges that AddOn has a global tenant query filter,
        // preventing EF Core from emitting a relationship-filter conflict warning.
        builder.HasOne(ma => ma.AddOn)
            .WithMany(a => a.MenuItemAddOns)
            .HasForeignKey(ma => ma.AddOnId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);

        // Unique index to prevent duplicate mappings
        builder.HasIndex(ma => new { ma.MenuItemId, ma.AddOnId })
            .IsUnique();
    }
}
