using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Restaurant.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

public class CartItemAddOnConfiguration : IEntityTypeConfiguration<CartItemAddOn>
{
    public void Configure(EntityTypeBuilder<CartItemAddOn> builder)
    {
        builder.ToTable("CartItemAddOns", schema: "restaurant");

        builder.HasKey(cia => cia.Id);

        builder.Property(cia => cia.Price)
            .HasPrecision(18, 2)
            .IsRequired();

        // One-to-many: CartItem -> CartItemAddOns
        // .IsRequired(false) acknowledges that CartItem has a global soft-delete query filter,
        // preventing EF Core from emitting a relationship-filter conflict warning.
        builder.HasOne(cia => cia.CartItem)
            .WithMany(ci => ci.CartItemAddOns)
            .HasForeignKey(cia => cia.CartItemId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired(false);

        // One-to-many lookup: AddOn -> CartItemAddOns
        // .IsRequired(false) acknowledges that AddOn has a global tenant query filter,
        // preventing EF Core from emitting a relationship-filter conflict warning.
        builder.HasOne(cia => cia.AddOn)
            .WithMany()
            .HasForeignKey(cia => cia.AddOnId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);
    }
}
