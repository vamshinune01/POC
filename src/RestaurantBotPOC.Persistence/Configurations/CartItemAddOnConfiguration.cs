using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestaurantBotPOC.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

public class CartItemAddOnConfiguration : IEntityTypeConfiguration<CartItemAddOn>
{
    public void Configure(EntityTypeBuilder<CartItemAddOn> builder)
    {
        builder.ToTable("CartItemAddOns");

        builder.HasKey(cia => cia.Id);

        builder.Property(cia => cia.Price)
            .HasPrecision(18, 2)
            .IsRequired();

        // One-to-many: CartItem -> CartItemAddOns
        builder.HasOne(cia => cia.CartItem)
            .WithMany(ci => ci.CartItemAddOns)
            .HasForeignKey(cia => cia.CartItemId)
            .OnDelete(DeleteBehavior.Cascade);

        // One-to-many lookup: AddOn -> CartItemAddOns
        builder.HasOne(cia => cia.AddOn)
            .WithMany()
            .HasForeignKey(cia => cia.AddOnId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
