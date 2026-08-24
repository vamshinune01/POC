using System;
using RestaurantBotPOC.Contracts.Common;

namespace Modules.Restaurant.Contracts.DTOs.Customer;

/// <summary>
/// Payload to request generating and sending a new OTP verification code.
/// </summary>
public class SendOtpRequest : IHaveTenantId
{
    /// <summary>
    /// Gets or sets the target guest customer's phone number.
    /// </summary>
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the restaurant location tenant identifier.
    /// </summary>
    public Guid TenantId { get; set; }
}
