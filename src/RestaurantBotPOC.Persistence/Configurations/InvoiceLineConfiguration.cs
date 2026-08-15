using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestaurantBotPOC.Platform.Core.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Entity Framework Core mapping configuration for InvoiceLine entity.
/// </summary>
public class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> builder)
    {
        builder.ToTable("InvoiceLines", schema: "platform");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.MetricType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(l => l.Quantity)
            .HasColumnType("decimal(18,4)");

        builder.Property(l => l.UnitPrice)
            .HasColumnType("decimal(18,4)");

        builder.Property(l => l.Amount)
            .HasColumnType("decimal(18,2)");
    }
}
