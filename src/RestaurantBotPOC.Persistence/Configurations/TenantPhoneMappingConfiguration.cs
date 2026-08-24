using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Restaurant.Domain.Entities;

namespace RestaurantBotPOC.Persistence.Configurations;

/// <summary>
/// Entity Framework Core mapping configuration for TenantPhoneMapping entity.
/// </summary>
public class TenantPhoneMappingConfiguration : IEntityTypeConfiguration<TenantPhoneMapping>
{
    public void Configure(EntityTypeBuilder<TenantPhoneMapping> builder)
    {
        builder.ToTable("TenantPhoneMappings", schema: "restaurant");

        builder.HasKey(m => m.Id);
    }
}
