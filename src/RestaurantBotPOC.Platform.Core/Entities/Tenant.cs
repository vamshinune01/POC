using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Platform.Core.Common;

namespace RestaurantBotPOC.Platform.Core.Entities;

/// <summary>
/// Represents a tenant - one independently isolated business/customer instance on the platform.
/// </summary>
public class Tenant : AuditableEntity
{
    /// <summary>
    /// Gets or sets the name of the tenant.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the unique slug of the tenant.
    /// </summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the description of the tenant.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the main phone number of the tenant.
    /// </summary>
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the main email address of the tenant.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the tenant's website URL.
    /// </summary>
    public string? Website { get; set; }

    /// <summary>
    /// Gets or sets the first line of the address.
    /// </summary>
    public string? AddressLine1 { get; set; }

    /// <summary>
    /// Gets or sets the second line of the address.
    /// </summary>
    public string? AddressLine2 { get; set; }

    /// <summary>
    /// Gets or sets the city where the tenant is located.
    /// </summary>
    public string? City { get; set; }

    /// <summary>
    /// Gets or sets the state or province.
    /// </summary>
    public string? State { get; set; }

    /// <summary>
    /// Gets or sets the postal or zip code.
    /// </summary>
    public string? PostalCode { get; set; }

    /// <summary>
    /// Gets or sets the country.
    /// </summary>
    public string? Country { get; set; }

    /// <summary>
    /// Gets or sets the URL to the tenant's logo.
    /// </summary>
    public string? LogoUrl { get; set; }

    /// <summary>
    /// Gets or sets the URL to the tenant's banner image.
    /// </summary>
    public string? BannerUrl { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether customer pickup ordering is enabled.
    /// Restaurant-specific - scheduled to move to RestaurantTenantSettings in Stage 4.
    /// </summary>
    public bool PickupEnabled { get; set; }

    /// <summary>
    /// Gets or sets the default food preparation time for pickup orders in minutes.
    /// Restaurant-specific - scheduled to move to RestaurantTenantSettings in Stage 4.
    /// </summary>
    public int PickupPreparationTimeMinutes { get; set; }

    /// <summary>
    /// Gets or sets the JSON string defining business hours.
    /// Restaurant-specific - scheduled to move to RestaurantTenantSettings in Stage 4.
    /// </summary>
    public string? BusinessHoursJson { get; set; }

    /// <summary>
    /// Gets or sets the cancellation grace period window in minutes.
    /// Restaurant-specific - scheduled to move to RestaurantTenantSettings in Stage 4.
    /// </summary>
    public int CancellationWindowMinutes { get; set; } = 2;

    /// <summary>
    /// Gets or sets the sales tax percentage.
    /// Restaurant-specific - scheduled to move to RestaurantTenantSettings in Stage 4.
    /// </summary>
    public decimal TaxPercentage { get; set; }

    /// <summary>
    /// Gets or sets the currency code (e.g. USD, EUR).
    /// </summary>
    public string Currency { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the local time zone identifier.
    /// </summary>
    public string? TimeZone { get; set; }

    /// <summary>
    /// Gets or sets the status of the tenant (Pending, Active, Suspended, Deactivated).
    /// </summary>
    public string Status { get; set; } = "Active";

    /// <summary>
    /// Gets or sets the industry module this tenant belongs to. A controlled string identifier
    /// (see <see cref="IndustryIds"/>), not an enum, so new industries don't require redeployment.
    /// </summary>
    public string IndustryId { get; set; } = IndustryIds.Restaurant;

    /// <summary>
    /// Gets or sets a value indicating whether the tenant profile is active.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the tenant is currently open and accepting orders.
    /// Restaurant-specific - scheduled to move to RestaurantTenantSettings in Stage 4.
    /// </summary>
    public bool IsOpen { get; set; } = true;

    /// <summary>
    /// Gets or sets a message shown to customers when the tenant is closed.
    /// Restaurant-specific - scheduled to move to RestaurantTenantSettings in Stage 4.
    /// </summary>
    public string? ClosedMessage { get; set; }

    /// <summary>
    /// Gets or sets the collection of users belonging to this tenant.
    /// </summary>
    public ICollection<TenantMembership> TenantMemberships { get; set; } = new List<TenantMembership>();
}
