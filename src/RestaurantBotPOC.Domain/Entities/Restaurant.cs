using RestaurantBotPOC.Domain.Common;

namespace RestaurantBotPOC.Domain.Entities;

/// <summary>
/// Represents a restaurant profile in the ordering system.
/// </summary>
public class Restaurant : AuditableEntity
{
    /// <summary>
    /// Gets or sets the name of the restaurant.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the description of the restaurant.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the main phone number of the restaurant.
    /// </summary>
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the main email address of the restaurant.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the restaurant's website URL.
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
    /// Gets or sets the city where the restaurant is located.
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
    /// Gets or sets the URL to the restaurant's logo.
    /// </summary>
    public string? LogoUrl { get; set; }

    /// <summary>
    /// Gets or sets the URL to the restaurant's banner image.
    /// </summary>
    public string? BannerUrl { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether customer pickup ordering is enabled.
    /// </summary>
    public bool PickupEnabled { get; set; }

    /// <summary>
    /// Gets or sets the default food preparation time for pickup orders in minutes.
    /// </summary>
    public int PickupPreparationTimeMinutes { get; set; }

    /// <summary>
    /// Gets or sets the JSON string defining business hours.
    /// </summary>
    public string? BusinessHoursJson { get; set; }

    /// <summary>
    /// Gets or sets the sales tax percentage.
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
    /// Gets or sets a value indicating whether the restaurant profile is active.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the restaurant is currently open and accepting orders.
    /// </summary>
    public bool IsOpen { get; set; } = true;

    /// <summary>
    /// Gets or sets a message shown to customers when the restaurant is closed (e.g. "Closed for maintenance").
    /// </summary>
    public string? ClosedMessage { get; set; }

    /// <summary>
    /// Gets or sets the collection of users belonging to this restaurant.
    /// </summary>
    public ICollection<User> Users { get; set; } = new List<User>();

    /// <summary>
    /// Gets or sets the collection of customers registered for this restaurant.
    /// </summary>
    public ICollection<Customer> Customers { get; set; } = new List<Customer>();

    /// <summary>
    /// Gets or sets the collection of orders placed at this restaurant.
    /// </summary>
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
