using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.BotCredential;

namespace RestaurantBotPOC.Api.Controllers;

/// <summary>
/// Platform-admin operations on bot credentials that aren't scoped to a single tenant - namely,
/// shared multi-tenant gateway credentials (e.g. a voice/IVR platform routed by dialed number).
/// Not exposed to tenant owners: a shared-gateway credential can reach every tenant, so creating
/// one is a platform-level decision, not a self-service one.
/// </summary>
[ApiController]
[Route("api/admin/bot-credentials")]
[Authorize(Roles = "Admin")]
public class AdminBotCredentialController : ControllerBase
{
    private readonly IBotCredentialService _botCredentialService;

    public AdminBotCredentialController(IBotCredentialService botCredentialService)
    {
        _botCredentialService = botCredentialService;
    }

    /// <summary>
    /// Creates a new shared, multi-tenant gateway bot credential. The raw key is returned once,
    /// in this response only.
    /// </summary>
    [HttpPost("shared-gateway")]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(ApiResponse<CreateBotCredentialResponse>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    public async Task<IActionResult> CreateSharedGateway([FromBody] CreateBotCredentialRequest request)
    {
        var result = await _botCredentialService.CreateSharedGatewayCredentialAsync(request);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return StatusCode(StatusCodes.Status201Created, result);
    }
}
