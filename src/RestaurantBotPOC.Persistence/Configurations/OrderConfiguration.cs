using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Restaurant.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Entity Framework Core mapping configuration for Order entity.
/// </summary>
public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders", schema: "restaurant");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.OrderNumber)
            .IsRequired()
            .HasMaxLength(50);

        // OrderNumber is a per-tenant sequence ("ORD-{date}-{tenant's Nth order that day}"), not
        // globally unique by design - BotOrderingService.GetOrderStatusAsync's own doc comment
        // already says as much. A global unique index on OrderNumber alone was a real bug: any two
        // tenants placing their first order of a given day both generate "ORD-{date}-0001" and the
        // second one's checkout fails outright on a duplicate-key violation. Scoping the
        // uniqueness to (TenantId, OrderNumber) matches what the generation logic actually
        // produces.
        builder.HasIndex(o => new { o.TenantId, o.OrderNumber })
            .IsUnique();

        builder.Property(o => o.Subtotal)
            .HasColumnType("decimal(18,2)");

        builder.Property(o => o.TaxAmount)
            .HasColumnType("decimal(18,2)");

        builder.Property(o => o.TotalAmount)
            .HasColumnType("decimal(18,2)");

        builder.Property(o => o.OrderStatus)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(o => o.PaymentStatus)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(o => o.PaymentMethod)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(o => o.CustomerNotes)
            .HasMaxLength(1000);

        // One-to-Many: Tenant -> Orders (Restrict delete). No inverse navigation on Tenant -
        // Platform Core must not carry a reference to the Restaurant-owned Order type.
        builder.HasOne(o => o.Tenant)
            .WithMany()
            .HasForeignKey(o => o.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        // One-to-Many: RestaurantCustomer -> Orders (Restrict delete)
        builder.HasOne(o => o.RestaurantCustomer)
            .WithMany(c => c.Orders)
            .HasForeignKey(o => o.RestaurantCustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        // One-to-Many: Order -> OrderItems (Cascade delete)
        // .IsRequired(false) acknowledges that Order has a global soft-delete query filter,
        // preventing EF Core from emitting a relationship-filter conflict warning.
        builder.HasMany(o => o.OrderItems)
            .WithOne(oi => oi.Order)
            .HasForeignKey(oi => oi.OrderId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired(false);

        // One-to-One: Order -> Payment (Cascade delete)
        // .IsRequired(false) acknowledges that Order has a global soft-delete query filter,
        // preventing EF Core from emitting a relationship-filter conflict warning.
        builder.HasOne(o => o.Payment)
            .WithOne(p => p.Order)
            .HasForeignKey<Payment>(p => p.OrderId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired(false);

        // Global query filter for soft delete
        builder.HasQueryFilter(o => !o.IsDeleted);
    }
}
