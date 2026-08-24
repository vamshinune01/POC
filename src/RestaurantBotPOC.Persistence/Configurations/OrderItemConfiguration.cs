using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Restaurant.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Entity Framework Core mapping configuration for OrderItem entity.
/// </summary>
public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems", schema: "restaurant");

        builder.HasKey(oi => oi.Id);

        builder.Property(oi => oi.ItemName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(oi => oi.UnitPrice)
            .HasColumnType("decimal(18,2)");

        builder.Property(oi => oi.SpiceLevelName)
            .HasMaxLength(50);

        builder.Property(oi => oi.SpecialInstructions)
            .HasMaxLength(500);

        // One-to-Many: MenuItem -> OrderItems (Restrict delete)
        // .IsRequired(false) acknowledges that MenuItem has a global tenant query filter,
        // preventing EF Core from emitting a relationship-filter conflict warning.
        builder.HasOne(oi => oi.MenuItem)
            .WithMany()
            .HasForeignKey(oi => oi.MenuItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);

        // One-to-Many: OrderItem -> OrderItemAddOns (Cascade delete)
        builder.HasMany(oi => oi.OrderItemAddOns)
            .WithOne(oia => oia.OrderItem)
            .HasForeignKey(oia => oia.OrderItemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
