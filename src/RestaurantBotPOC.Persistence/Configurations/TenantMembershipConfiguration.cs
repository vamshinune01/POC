using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestaurantBotPOC.Platform.Core.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

public class TenantMembershipConfiguration : IEntityTypeConfiguration<TenantMembership>
{
    public void Configure(EntityTypeBuilder<TenantMembership> builder)
    {
        builder.ToTable("TenantMemberships", schema: "platform");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Role)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(m => m.Status)
            .IsRequired()
            .HasMaxLength(20)
            .HasDefaultValue("Active");

        // Unique constraint on UserId and TenantId
        builder.HasIndex(m => new { m.UserId, m.TenantId })
            .IsUnique();

        // Foreign keys mapping with Restrict delete behavior
        builder.HasOne(m => m.User)
            .WithMany(u => u.TenantMemberships)
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Tenant)
            .WithMany(t => t.TenantMemberships)
            .HasForeignKey(m => m.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        // Optimistic concurrency row version shadow property for PostgreSQL
        builder.Property<uint>("xmin")
            .HasColumnName("xmin")
            .IsRowVersion();

        // Apply soft delete query filter
        builder.HasQueryFilter(m => !m.IsDeleted);
    }
}
