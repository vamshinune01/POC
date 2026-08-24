using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Restaurant.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

public class CustomerOtpConfiguration : IEntityTypeConfiguration<CustomerOtp>
{
    public void Configure(EntityTypeBuilder<CustomerOtp> builder)
    {
        builder.ToTable("CustomerOtps", schema: "restaurant");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.PhoneNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(o => o.OtpCode)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(o => o.ExpiresAt)
            .IsRequired();

        builder.Property(o => o.IsVerified)
            .IsRequired()
            .HasDefaultValue(false);

        // Index for fast lookups during verification
        builder.HasIndex(o => new { o.PhoneNumber, o.TenantId, o.ExpiresAt });

        // Relationship mapping
        builder.HasOne(o => o.Tenant)
            .WithMany()
            .HasForeignKey(o => o.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        // Apply soft delete query filter
        builder.HasQueryFilter(o => !o.IsDeleted);
    }
}
