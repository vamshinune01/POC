using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Restaurant.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Database configuration mappings for the BotSession entity.
/// </summary>
public class BotSessionConfiguration : IEntityTypeConfiguration<BotSession>
{
    public void Configure(EntityTypeBuilder<BotSession> builder)
    {
        builder.ToTable("BotSessions", schema: "restaurant");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.SessionId)
            .IsRequired()
            .HasMaxLength(150);

        builder.HasIndex(s => s.SessionId)
            .IsUnique();

        builder.Property(s => s.Channel)
            .HasConversion<string>()
            .HasMaxLength(50);

        // One-to-many relationship: Tenant -> BotSessions
        builder.HasOne(s => s.Tenant)
            .WithMany()
            .HasForeignKey(s => s.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        // One-to-many relationship: RestaurantCustomer -> BotSessions (optional)
        builder.HasOne(s => s.RestaurantCustomer)
            .WithMany()
            .HasForeignKey(s => s.RestaurantCustomerId)
            .OnDelete(DeleteBehavior.SetNull);

        // Apply soft delete query filter
        builder.HasQueryFilter(s => !s.IsDeleted);
    }
}
