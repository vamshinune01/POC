using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestaurantBotPOC.Platform.Core.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

public class TenantBotCredentialConfiguration : IEntityTypeConfiguration<TenantBotCredential>
{
    public void Configure(EntityTypeBuilder<TenantBotCredential> builder)
    {
        builder.ToTable("TenantBotCredentials", schema: "platform");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.KeyHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(c => c.Label)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(c => c.Status)
            .IsRequired()
            .HasMaxLength(20)
            .HasDefaultValue("Active");

        // Lookup index: every bot request resolves its tenant by hashing the presented key
        // and looking this up, so it must be unique and fast.
        builder.HasIndex(c => c.KeyHash).IsUnique();

        builder.HasOne(c => c.Tenant)
            .WithMany()
            .HasForeignKey(c => c.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        // Deliberately no tenant query filter here: TenantId is nullable (Guid?), which the
        // DbContext's automatic tenant-filter loop only applies to non-nullable Guid TenantId
        // properties. This table must be queryable before tenant context exists, by design.
        builder.HasQueryFilter(c => !c.IsDeleted);
    }
}
