using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Restaurant.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Database configuration for the AddOn entity.
/// </summary>
public class AddOnConfiguration : IEntityTypeConfiguration<AddOn>
{
    public void Configure(EntityTypeBuilder<AddOn> builder)
    {
        builder.ToTable("AddOns", schema: "restaurant");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.Description)
            .HasMaxLength(500);

        builder.Property(a => a.Price)
            .HasColumnType("decimal(18,2)");

        // Relationship to Tenant
        builder.HasOne(a => a.Tenant)
            .WithMany()
            .HasForeignKey(a => a.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        // Apply soft delete query filter
        builder.HasQueryFilter(a => !a.IsDeleted);
    }
}
