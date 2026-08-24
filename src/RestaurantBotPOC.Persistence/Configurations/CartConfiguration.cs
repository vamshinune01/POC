using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Restaurant.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

public class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    public void Configure(EntityTypeBuilder<Cart> builder)
    {
        builder.ToTable("Carts", schema: "restaurant");

        builder.HasKey(c => c.Id);

        // One-to-one: RestaurantCustomer <-> Cart (A customer has at most one cart)
        builder.HasOne(c => c.RestaurantCustomer)
            .WithOne(cust => cust.Cart)
            .HasForeignKey<Cart>(c => c.RestaurantCustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        // One-to-many lookup: Tenant -> Carts
        builder.HasOne(c => c.Tenant)
            .WithMany()
            .HasForeignKey(c => c.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        // Soft delete query filter
        builder.HasQueryFilter(c => !c.IsDeleted);

        // Unique index: RestaurantCustomerId to enforce one cart per customer
        builder.HasIndex(c => c.RestaurantCustomerId).IsUnique().HasFilter("\"IsDeleted\" = false");
    }
}
