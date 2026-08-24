using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RestaurantBotPOC.Api.Filters;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.BotCredential;

namespace RestaurantBotPOC.Api.Controllers;

/// <summary>
/// Lets a tenant manage its own bot credentials (used to authenticate /api/bot requests, e.g. a
/// website chat widget or WhatsApp integration bound to this tenant specifically).
/// </summary>
[ApiController]
[Route("api/tenants/{tenantId:guid}/bot-credentials")]
[AuthorizeTenant(Roles = "RestaurantOwner,Manager")]
public class BotCredentialController : ControllerBase
{
    private readonly IBotCredentialService _botCredentialService;

    public BotCredentialController(IBotCredentialService botCredentialService)
    {
        _botCredentialService = botCredentialService;
    }

    /// <summary>
    /// Creates a new bot credential for this tenant. The raw key is returned once, in this
    /// response only.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(ApiResponse<CreateBotCredentialResponse>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Create([FromRoute] Guid tenantId, [FromBody] CreateBotCredentialRequest request)
    {
        var result = await _botCredentialService.CreateTenantCredentialAsync(tenantId, request);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Lists this tenant's bot credentials. Raw keys and hashes are never returned.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<IReadOnlyList<BotCredentialDto>>))]
    public async Task<IActionResult> List([FromRoute] Guid tenantId)
    {
        var result = await _botCredentialService.ListTenantCredentialsAsync(tenantId);
        return Ok(result);
    }

    /// <summary>
    /// Revokes a bot credential belonging to this tenant.
    /// </summary>
    [HttpPost("{credentialId:guid}/revoke")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Revoke([FromRoute] Guid tenantId, [FromRoute] Guid credentialId)
    {
        var result = await _botCredentialService.RevokeTenantCredentialAsync(tenantId, credentialId);
        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }
}
