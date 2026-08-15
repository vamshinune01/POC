using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestaurantBotPOC.Platform.Core.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Entity Framework Core mapping configuration for PricingPlanRate entity.
/// </summary>
public class PricingPlanRateConfiguration : IEntityTypeConfiguration<PricingPlanRate>
{
    public void Configure(EntityTypeBuilder<PricingPlanRate> builder)
    {
        builder.ToTable("PricingPlanRates", schema: "platform");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.MetricType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(r => r.UnitPrice)
            .HasColumnType("decimal(18,4)");

        builder.HasIndex(r => new { r.PricingPlanId, r.MetricType }).IsUnique();
    }
}
