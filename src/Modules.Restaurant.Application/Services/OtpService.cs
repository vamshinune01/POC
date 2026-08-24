using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Application.Services;

/// <summary>
/// Service implementing customer guest OTP verification workflow.
/// </summary>
public class OtpService : IOtpService
{
    private static readonly TimeSpan SessionValidityWindow = TimeSpan.FromMinutes(60);

    private readonly IRestaurantUnitOfWork _unitOfWork;
    private readonly ITenantRepository _tenantRepository;
    private readonly ILogger<OtpService> _logger;
    private readonly ITenantContext _tenantContext;
    private readonly bool _allowTestBypassCode;

    public OtpService(
        IRestaurantUnitOfWork unitOfWork, ITenantRepository tenantRepository, ILogger<OtpService> logger, ITenantContext tenantContext, IConfiguration configuration)
    {
        _unitOfWork = unitOfWork;
        _tenantRepository = tenantRepository;
        _logger = logger;
        _tenantContext = tenantContext;
        // Defaults to false/absent. deploy.yml never sets this key, so it is structurally absent
        // in production regardless of environment name - a developer must explicitly opt in via
        // their own local appsettings.Development.json to use the test bypass code below.
        _allowTestBypassCode = configuration.GetValue<bool>("OtpSettings:AllowTestBypassCode");
    }

    /// <summary>
    /// If tenant context isn't already established, sets it from the given (client-supplied)
    /// tenant id - this AllowAnonymous flow has no other way to learn the tenant. If context IS
    /// already established, verifies the requested id matches rather than letting a
    /// client-supplied id override it.
    /// </summary>
    private bool EnsureRequestedTenantMatchesContext(Guid requestedTenantId)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            _tenantContext.SetTenantId(requestedTenantId);
            return true;
        }

        return _tenantContext.TenantId.Value == requestedTenantId;
    }

    /// <inheritdoc />
    public async Task<BaseResponse> SendOtpAsync(string phoneNumber, Guid tenantId)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            return new BaseResponse
            {
                Success = false,
                Message = "Validation failed.",
                Errors = new List<string> { "Phone number is required." }
            };
        }

        // Validate tenant exists
        var tenant = await _tenantRepository.GetByIdAsync(tenantId);
        if (tenant == null || tenant.IsDeleted || !tenant.IsActive)
        {
            return new BaseResponse
            {
                Success = false,
                Message = "Validation failed.",
                Errors = new List<string> { "Restaurant location not found or inactive." }
            };
        }

        if (!EnsureRequestedTenantMatchesContext(tenantId))
        {
            return new BaseResponse
            {
                Success = false,
                Message = "Validation failed.",
                Errors = new List<string> { "Tenant mismatch." }
            };
        }

        // 1. Soft-delete any existing OTP records for this phone number + tenant
        var existingOtps = await _unitOfWork.CustomerOtps.FindAsync(o => 
            o.PhoneNumber == phoneNumber && 
            o.TenantId == tenantId && 
            !o.IsDeleted);

        foreach (var oldOtp in existingOtps)
        {
            oldOtp.IsDeleted = true;
            oldOtp.ModifiedDate = DateTime.UtcNow;
            oldOtp.ModifiedBy = "SystemOtpService";
        }

        // 2. Generate a random 6-digit OTP code
        var random = new Random();
        var otpCode = random.Next(100000, 999999).ToString();

        // 3. Create new OTP record (5-minute expiration)
        var newOtp = new CustomerOtp
        {
            Id = Guid.NewGuid(),
            PhoneNumber = phoneNumber,
            TenantId = tenantId,
            OtpCode = otpCode,
            ExpiresAt = DateTime.UtcNow.AddMinutes(5),
            IsVerified = false,
            CreatedDate = DateTime.UtcNow,
            CreatedBy = "SystemOtpService"
        };

        await _unitOfWork.CustomerOtps.AddAsync(newOtp);
        await _unitOfWork.SaveChangesAsync();

        // 4. Log/simulate SMS delivery
        _logger.LogInformation("SMS Delivery Mock: OTP code sent to {PhoneNumber} for Tenant {TenantId} -> Code: {OtpCode}", 
            phoneNumber, tenantId, otpCode);

        return new BaseResponse
        {
            Success = true,
            Message = "OTP code sent successfully."
        };
    }

    /// <inheritdoc />
    public async Task<ApiResponse<string>> VerifyOtpAsync(string phoneNumber, Guid tenantId, string code)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber) || string.IsNullOrWhiteSpace(code))
        {
            return ApiResponse<string>.FailureResponse(new List<string> { "Phone number and OTP code are required." });
        }

        if (!EnsureRequestedTenantMatchesContext(tenantId))
        {
            return ApiResponse<string>.FailureResponse(new List<string> { "Tenant mismatch." });
        }

        CustomerOtp? otp = null;

        // Master bypass for integration tests - only active when explicitly enabled via
        // OtpSettings:AllowTestBypassCode (see constructor). Never set in production config.
        if (_allowTestBypassCode && code == "123456")
        {
            var matches = await _unitOfWork.CustomerOtps.FindAsync(o => 
                o.PhoneNumber == phoneNumber && 
                o.TenantId == tenantId && 
                !o.IsDeleted);
            otp = matches.OrderByDescending(o => o.CreatedDate).FirstOrDefault();

            if (otp == null)
            {
                otp = new CustomerOtp
                {
                    Id = Guid.NewGuid(),
                    PhoneNumber = phoneNumber,
                    TenantId = tenantId,
                    OtpCode = "123456",
                    ExpiresAt = DateTime.UtcNow.AddMinutes(5),
                    IsVerified = true,
                    VerifiedAt = DateTime.UtcNow,
                    CreatedDate = DateTime.UtcNow,
                    CreatedBy = "TestBypass"
                };
                await _unitOfWork.CustomerOtps.AddAsync(otp);
            }
            else
            {
                otp.IsVerified = true;
                otp.VerifiedAt = DateTime.UtcNow;
                otp.ExpiresAt = DateTime.UtcNow.AddMinutes(5);
                otp.OtpCode = "123456";
            }
            await _unitOfWork.SaveChangesAsync();
            return ApiResponse<string>.SuccessResponse(otp.Id.ToString(), "OTP verified successfully (Test Bypass).");
        }

        // 1. Find the latest unexpired, unverified OTP record
        var queryMatches = await _unitOfWork.CustomerOtps.FindAsync(o => 
            o.PhoneNumber == phoneNumber && 
            o.TenantId == tenantId && 
            o.OtpCode == code && 
            !o.IsVerified && 
            !o.IsDeleted);

        otp = queryMatches.OrderByDescending(o => o.CreatedDate).FirstOrDefault();

        if (otp == null)
        {
            return ApiResponse<string>.FailureResponse(new List<string> { "Invalid or expired OTP code." });
        }

        // 2. Check expiration window (5-minutes) - this is the code-entry window, not the guest
        // session window; ExpiresAt is extended below once the code is confirmed correct.
        if (otp.ExpiresAt < DateTime.UtcNow)
        {
            return ApiResponse<string>.FailureResponse(new List<string> { "OTP code has expired. Please request a new one." });
        }

        // 3. Mark OTP verified, and extend ExpiresAt into a session-length window - IsPhoneVerifiedAsync
        // uses this same field to gate guest cart/order/profile access for the rest of the
        // customer's shopping session, which needs to outlast the short code-entry window.
        otp.IsVerified = true;
        otp.VerifiedAt = DateTime.UtcNow;
        otp.ExpiresAt = DateTime.UtcNow.Add(SessionValidityWindow);
        otp.ModifiedDate = DateTime.UtcNow;
        otp.ModifiedBy = "SystemOtpService";

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("OTP successfully verified for {PhoneNumber} at Tenant {TenantId}. Verification ID: {VerificationId}",
            phoneNumber, tenantId, otp.Id);

        // 4. Return OTP verification ID (validation token)
        return ApiResponse<string>.SuccessResponse(otp.Id.ToString(), "OTP verified successfully.");
    }

    public async Task<bool> IsPhoneVerifiedAsync(string phoneNumber, Guid tenantId)
    {
        var verifiedOtps = await _unitOfWork.CustomerOtps.FindAsync(o =>
            o.PhoneNumber == phoneNumber &&
            o.TenantId == tenantId &&
            o.IsVerified &&
            o.ExpiresAt >= DateTime.UtcNow &&
            !o.IsDeleted);

        return verifiedOtps.Any();
    }
}
