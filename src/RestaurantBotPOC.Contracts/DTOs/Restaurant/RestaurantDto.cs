namespace RestaurantBotPOC.Contracts.DTOs.Restaurant;

/// <summary>
/// Data Transfer Object representing detailed restaurant profile information.
/// </summary>
public class RestaurantDto
{
    /// <summary>
    /// Gets or sets the unique identifier of the restaurant.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the name of the restaurant.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the phone number.
    /// </summary>
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the email address.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the website URL.
    /// </summary>
    public string? Website { get; set; }

    /// <summary>
    /// Gets or sets the address line 1.
    /// </summary>
    public string? AddressLine1 { get; set; }

    /// <summary>
    /// Gets or sets the address line 2.
    /// </summary>
    public string? AddressLine2 { get; set; }

    /// <summary>
    /// Gets or sets the city.
    /// </summary>
    public string? City { get; set; }

    /// <summary>
    /// Gets or sets the state.
    /// </summary>
    public string? State { get; set; }

    /// <summary>
    /// Gets or sets the postal/zip code.
    /// </summary>
    public string? PostalCode { get; set; }

    /// <summary>
    /// Gets or sets the country.
    /// </summary>
    public string? Country { get; set; }

    /// <summary>
    /// Gets or sets the logo image URL.
    /// </summary>
    public string? LogoUrl { get; set; }

    /// <summary>
    /// Gets or sets the banner image URL.
    /// </summary>
    public string? BannerUrl { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether pickup ordering is enabled.
    /// </summary>
    public bool PickupEnabled { get; set; }

    /// <summary>
    /// Gets or sets the pickup preparation time in minutes.
    /// </summary>
    public int PickupPreparationTimeMinutes { get; set; }

    /// <summary>
    /// Gets or sets the business hours json configuration.
    /// </summary>
    public string? BusinessHoursJson { get; set; }

    /// <summary>
    /// Gets or sets the tax percentage.
    /// </summary>
    public decimal TaxPercentage { get; set; }

    /// <summary>
    /// Gets or sets the currency.
    /// </summary>
    public string Currency { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the timezone.
    /// </summary>
    public string? TimeZone { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the restaurant profile is active.
    /// </summary>
    public bool IsActive { get; set; }
}
