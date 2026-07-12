using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestaurantBotPOC.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Database configuration mappings for the BotSession entity.
/// </summary>
public class BotSessionConfiguration : IEntityTypeConfiguration<BotSession>
{
    public void Configure(EntityTypeBuilder<BotSession> builder)
    {
        builder.ToTable("BotSessions");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.SessionId)
            .IsRequired()
            .HasMaxLength(150);

        builder.HasIndex(s => s.SessionId)
            .IsUnique();

        builder.Property(s => s.Channel)
            .HasConversion<string>()
            .HasMaxLength(50);

        // One-to-many relationship: Restaurant -> BotSessions
        builder.HasOne(s => s.Restaurant)
            .WithMany()
            .HasForeignKey(s => s.RestaurantId)
            .OnDelete(DeleteBehavior.Restrict);

        // One-to-many relationship: Customer -> BotSessions (optional)
        builder.HasOne(s => s.Customer)
            .WithMany()
            .HasForeignKey(s => s.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);

        // Apply soft delete query filter
        builder.HasQueryFilter(s => !s.IsDeleted);
    }
}
