using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Restaurant.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Entity Framework Core mapping configuration for OrderItemAddOn entity.
/// </summary>
public class OrderItemAddOnConfiguration : IEntityTypeConfiguration<OrderItemAddOn>
{
    public void Configure(EntityTypeBuilder<OrderItemAddOn> builder)
    {
        builder.ToTable("OrderItemAddOns", schema: "restaurant");

        builder.HasKey(oia => oia.Id);

        builder.Property(oia => oia.AddOnName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(oia => oia.Price)
            .HasColumnType("decimal(18,2)");
    }
}
