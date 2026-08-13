namespace RestaurantBotPOC.Contracts.DTOs.Tenant;

/// <summary>
/// Server response payload representing tenant details.
/// </summary>
public class TenantResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Website { get; set; }
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PostalCode { get; set; }
    public string? Country { get; set; }
    public string? LogoUrl { get; set; }
    public string? BannerUrl { get; set; }
    public bool PickupEnabled { get; set; }
    public int PickupPreparationTimeMinutes { get; set; }
    public string? BusinessHoursJson { get; set; }
    public decimal TaxPercentage { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string? TimeZone { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedDate { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? ModifiedDate { get; set; }
    public string? ModifiedBy { get; set; }
}
