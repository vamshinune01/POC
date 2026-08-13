using System;
using System.Threading.Tasks;
using RestaurantBotPOC.Contracts.Common;

namespace RestaurantBotPOC.Application.Interfaces;

/// <summary>
/// Service handling guest customer phone number OTP (One-Time Password) generation, delivery simulation, and verification.
/// </summary>
public interface IOtpService
{
    /// <summary>
    /// Generates a new OTP code, invalidates old ones, and logs/simulates sending it.
    /// </summary>
    Task<BaseResponse> SendOtpAsync(string phoneNumber, Guid tenantId);

    /// <summary>
    /// Verifies the OTP code for the given phone number and tenant, returning a validation token (verification ID) on success.
    /// </summary>
    Task<ApiResponse<string>> VerifyOtpAsync(string phoneNumber, Guid tenantId, string code);
}
