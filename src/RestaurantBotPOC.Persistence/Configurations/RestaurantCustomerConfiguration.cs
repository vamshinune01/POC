using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Restaurant.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

public class RestaurantCustomerConfiguration : IEntityTypeConfiguration<RestaurantCustomer>
{
    public void Configure(EntityTypeBuilder<RestaurantCustomer> builder)
    {
        builder.ToTable("RestaurantCustomers", schema: "restaurant");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.FirstName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(c => c.LastName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(c => c.PhoneNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(c => c.Email)
            .IsRequired()
            .HasMaxLength(150);

        // One-to-many: Tenant -> RestaurantCustomers. No inverse navigation on Tenant -
        // Platform Core must not carry a reference to the Restaurant-owned RestaurantCustomer type.
        builder.HasOne(c => c.Tenant)
            .WithMany()
            .HasForeignKey(c => c.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        // Soft delete query filter
        builder.HasQueryFilter(c => !c.IsDeleted);

        // Indexes for performance
        builder.HasIndex(c => new { c.TenantId, c.Email }).IsUnique();
    }
}
