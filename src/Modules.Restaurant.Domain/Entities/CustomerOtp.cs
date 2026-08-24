using System;
using RestaurantBotPOC.Platform.Core.Common;
using RestaurantBotPOC.Platform.Core.Entities;

namespace Modules.Restaurant.Domain.Entities;

/// <summary>
/// Represents a guest customer's OTP (One-Time Password) verification code.
/// </summary>
public class CustomerOtp : AuditableEntity
{
    /// <summary>
    /// Gets or sets the target guest customer's phone number.
    /// </summary>
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the associated tenant (restaurant location) identifier.
    /// </summary>
    public Guid TenantId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the tenant.
    /// </summary>
    public Tenant Tenant { get; set; } = null!;

    /// <summary>
    /// Gets or sets the generated OTP verification code.
    /// </summary>
    public string OtpCode { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the expiration timestamp.
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this OTP has been successfully verified.
    /// </summary>
    public bool IsVerified { get; set; }

    /// <summary>
    /// Gets or sets the timestamp when the OTP was verified.
    /// </summary>
    public DateTime? VerifiedAt { get; set; }
}
