using System;
using RestaurantBotPOC.Contracts.Common;

namespace Modules.Restaurant.Contracts.DTOs.Customer;

/// <summary>
/// Payload to verify a guest customer's OTP code.
/// </summary>
public class VerifyOtpRequest : IHaveTenantId
{
    /// <summary>
    /// Gets or sets the target guest customer's phone number.
    /// </summary>
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the restaurant location tenant identifier.
    /// </summary>
    public Guid TenantId { get; set; }

    /// <summary>
    /// Gets or sets the OTP code entered by the user.
    /// </summary>
    public string OtpCode { get; set; } = string.Empty;
}
