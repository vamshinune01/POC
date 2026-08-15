using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestaurantBotPOC.Platform.Core.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Entity Framework Core mapping configuration for Adjustment entity.
/// </summary>
public class AdjustmentConfiguration : IEntityTypeConfiguration<Adjustment>
{
    public void Configure(EntityTypeBuilder<Adjustment> builder)
    {
        builder.ToTable("Adjustments", schema: "platform");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Amount)
            .HasColumnType("decimal(18,2)");

        builder.Property(a => a.Reason)
            .IsRequired()
            .HasMaxLength(500);
    }
}
