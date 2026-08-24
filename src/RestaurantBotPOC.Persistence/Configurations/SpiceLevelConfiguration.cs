using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Restaurant.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Database configuration for the SpiceLevel entity.
/// </summary>
public class SpiceLevelConfiguration : IEntityTypeConfiguration<SpiceLevel>
{
    public void Configure(EntityTypeBuilder<SpiceLevel> builder)
    {
        builder.ToTable("SpiceLevels", schema: "restaurant");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(s => s.Name)
            .IsUnique();
    }
}
