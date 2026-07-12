using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Auth;

namespace RestaurantBotPOC.Api.Controllers;

/// <summary>
/// Handles user login requests.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IValidator<LoginRequest> _validator;

    public AuthController(IAuthService authService, IValidator<LoginRequest> validator)
    {
        _authService = authService;
        _validator = validator;
    }

    /// <summary>
    /// Authenticates user credentials and returns a JWT access token.
    /// </summary>
    /// <param name="request">The user login credentials.</param>
    /// <returns>An ApiResponse holding the LoginResponse DTO.</returns>
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<LoginResponse>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var validationResult = await _validator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var response = await _authService.LoginAsync(request);
        if (!response.Success)
        {
            return Unauthorized(response);
        }

        return Ok(response);
    }
}
