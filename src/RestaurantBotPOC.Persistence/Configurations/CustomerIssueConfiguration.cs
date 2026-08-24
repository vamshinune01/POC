using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Restaurant.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

public class CustomerIssueConfiguration : IEntityTypeConfiguration<CustomerIssue>
{
    public void Configure(EntityTypeBuilder<CustomerIssue> builder)
    {
        builder.ToTable("CustomerIssues", schema: "restaurant");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.IssueType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(i => i.Description)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(i => i.Status)
            .IsRequired()
            .HasMaxLength(20)
            .HasDefaultValue("Open");

        builder.Property(i => i.ResolutionNotes)
            .HasMaxLength(1000);

        // Indexes for indexing and searches
        builder.HasIndex(i => i.TenantId);
        builder.HasIndex(i => i.OrderId);

        // Relationship mappings
        builder.HasOne(i => i.Order)
            .WithMany()
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Tenant)
            .WithMany()
            .HasForeignKey(i => i.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        // Apply soft delete query filter
        builder.HasQueryFilter(i => !i.IsDeleted);
    }
}
