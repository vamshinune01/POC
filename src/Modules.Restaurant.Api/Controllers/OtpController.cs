using System.Threading.Tasks;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.Interfaces;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Customer;

namespace Modules.Restaurant.Api.Controllers;

/// <summary>
/// API handling customer phone number One-Time Password (OTP) requests.
/// </summary>
[ApiController]
[Route("api/customer/otp")]
[AllowAnonymous]
[Produces("application/json")]
public class OtpController : ControllerBase
{
    private readonly IOtpService _otpService;
    private readonly IValidator<SendOtpRequest> _sendValidator;
    private readonly IValidator<VerifyOtpRequest> _verifyValidator;

    public OtpController(
        IOtpService otpService,
        IValidator<SendOtpRequest> sendValidator,
        IValidator<VerifyOtpRequest> verifyValidator)
    {
        _otpService = otpService;
        _sendValidator = sendValidator;
        _verifyValidator = verifyValidator;
    }

    /// <summary>
    /// Generates and sends a new OTP code to the customer phone number.
    /// </summary>
    [HttpPost("send")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    public async Task<IActionResult> SendOtp([FromBody] SendOtpRequest request)
    {
        var validationResult = await _sendValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var result = await _otpService.SendOtpAsync(request.PhoneNumber, request.TenantId);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Verifies the OTP code for the customer phone number.
    /// </summary>
    [HttpPost("verify")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<string>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest request)
    {
        var validationResult = await _verifyValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var result = await _otpService.VerifyOtpAsync(request.PhoneNumber, request.TenantId, request.OtpCode);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }
}
