using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.Interfaces;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Bot;
using RestaurantBotPOC.Contracts.Platform;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Api.Controllers;

/// <summary>
/// AI Ordering Integration API.
/// Serves Kore.ai chatbot, voice IVR, and messaging channel bots.
/// Bypass regular JWT authentication, secured via X-Bot-Api-Key header.
/// </summary>
[ApiController]
[Route("api/bot")]
[AllowAnonymous]
[Produces("application/json")]
public class BotOrderingController : ControllerBase
{
    private readonly IBotOrderingService _botService;
    private readonly IValidator<BotSessionRequest> _sessionValidator;
    private readonly IValidator<BotAddToCartRequest> _addToCartValidator;
    private readonly IValidator<BotCheckoutRequest> _checkoutValidator;
    private readonly IAIOrchestrator _aiOrchestrator;
    private readonly IConversationContextStore _conversationContextStore;
    private readonly ITenantContext _tenantContext;

    public BotOrderingController(
        IBotOrderingService botService,
        IValidator<BotSessionRequest> sessionValidator,
        IValidator<BotAddToCartRequest> addToCartValidator,
        IValidator<BotCheckoutRequest> checkoutValidator,
        IAIOrchestrator aiOrchestrator,
        IConversationContextStore conversationContextStore,
        ITenantContext tenantContext)
    {
        _botService = botService;
        _sessionValidator = sessionValidator;
        _addToCartValidator = addToCartValidator;
        _checkoutValidator = checkoutValidator;
        _aiOrchestrator = aiOrchestrator;
        _conversationContextStore = conversationContextStore;
        _tenantContext = tenantContext;
    }

    /// <summary>
    /// Starts a bot customer session, creating the customer profile if the phone number is new.
    /// </summary>
    [HttpPost("session/start")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<BotSessionResponse>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    public async Task<IActionResult> StartSession([FromBody] BotSessionRequest request)
    {
        var validationResult = await _sessionValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var result = await _botService.StartSessionAsync(request);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Retrieves a simplified menu structure optimized for AI platform entity parsing.
    /// </summary>
    [HttpGet("menu/{tenantId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<BotMenuResponse>))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetMenu([FromRoute] Guid tenantId)
    {
        var result = await _botService.GetBotMenuAsync(tenantId);
        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Searches menu items by term for AI entity resolution.
    /// </summary>
    [HttpGet("menu/{tenantId:guid}/search")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<IReadOnlyList<MenuSearchResponse>>))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> SearchMenu([FromRoute] Guid tenantId, [FromQuery] string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return Ok(ApiResponse<IReadOnlyList<MenuSearchResponse>>.SuccessResponse(new List<MenuSearchResponse>()));
        }

        var result = await _botService.SearchMenuAsync(tenantId, query);
        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Resolves natural language spice level and add-on names to their IDs and adds the item to the cart.
    /// </summary>
    [HttpPost("cart/add-item")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<BotCartResponse>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    public async Task<IActionResult> AddToCart([FromBody] BotAddToCartRequest request)
    {
        var validationResult = await _addToCartValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var result = await _botService.AddToCartAsync(request);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Retrieves a simplified shopping cart summary for conversational bots.
    /// </summary>
    [HttpGet("cart/{restaurantCustomerId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<BotCartResponse>))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetCart([FromRoute] Guid restaurantCustomerId)
    {
        var result = await _botService.GetCartAsync(restaurantCustomerId);
        return Ok(result);
    }

    /// <summary>
    /// Removes a specified item from the customer's cart.
    /// </summary>
    [HttpDelete("cart/item/{cartItemId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<bool>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    public async Task<IActionResult> RemoveCartItem([FromRoute] Guid cartItemId)
    {
        var result = await _botService.RemoveCartItemAsync(cartItemId);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Submits customer cart checkout to place a pickup order.
    /// </summary>
    [HttpPost("order/place")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<BotOrderResponse>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    public async Task<IActionResult> PlaceOrder([FromBody] BotCheckoutRequest request)
    {
        var validationResult = await _checkoutValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var result = await _botService.PlaceOrderAsync(request);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Queries real-time order status by order reference tracking number.
    /// </summary>
    [HttpGet("order/status/{orderNumber}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<BotOrderResponse>))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetOrderStatus([FromRoute] string orderNumber, [FromQuery] string? phoneNumber = null)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            return BadRequest(ApiResponse<BotOrderResponse>.FailureResponse(
                new List<string> { "Order number is required." }));
        }

        var result = await _botService.GetOrderStatusAsync(orderNumber, phoneNumber);
        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Retrieves full detailed info about a restaurant for bot consumption (Dialogue 9 FAQ).
    /// </summary>
    [HttpGet("tenant/{tenantId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<BotTenantResponse>))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetRestaurantDetails([FromRoute] Guid tenantId)
    {
        var result = await _botService.GetRestaurantDetailsAsync(tenantId);
        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Updates quantity of a specified item in the customer's cart.
    /// </summary>
    [HttpPut("cart/item/{cartItemId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<BotCartResponse>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    public async Task<IActionResult> UpdateCartItem([FromRoute] Guid cartItemId, [FromBody] int quantity)
    {
        if (quantity <= 0)
        {
            return BadRequest(ApiResponse<BotCartResponse>.FailureResponse(
                new List<string> { "Quantity must be greater than zero. Use DELETE endpoint to remove items." }));
        }

        var result = await _botService.UpdateCartItemQuantityAsync(cartItemId, quantity);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Clears the customer's shopping cart.
    /// </summary>
    [HttpDelete("cart/{restaurantCustomerId:guid}/clear")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<bool>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    public async Task<IActionResult> ClearCart([FromRoute] Guid restaurantCustomerId)
    {
        var result = await _botService.ClearCartAsync(restaurantCustomerId);
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Runs one AI-orchestrated conversation turn (Phase 3 Step 5.4). Send
    /// {"tool":"search_menu","arguments":{"query":"..."}} to invoke a capability directly, or any
    /// other message to get back the list of tools available for this tenant's industry - see
    /// RuleBasedAIOrchestrator for why this is a protocol dispatcher rather than NLU.
    /// </summary>
    [HttpPost("converse")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<AIConverseResponse>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Converse([FromBody] AIConverseRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(ApiResponse<AIConverseResponse>.FailureResponse(
                new List<string> { "'message' is required." }));
        }

        // Same trust pattern as GetMenu/SearchMenu: a tenant-bound bot credential already set
        // context via BotCredentialResolutionMiddleware, in which case a body TenantId is only
        // cross-checked, never trusted to override it. A shared-gateway credential has no tenant
        // context yet, so the body value is what establishes it.
        Guid tenantId;
        if (_tenantContext.TenantId.HasValue)
        {
            if (request.TenantId.HasValue && request.TenantId.Value != _tenantContext.TenantId.Value)
            {
                return BadRequest(ApiResponse<AIConverseResponse>.FailureResponse(
                    new List<string> { "The requested tenant does not match the authenticated bot credential." }));
            }

            tenantId = _tenantContext.TenantId.Value;
        }
        else if (request.TenantId.HasValue)
        {
            tenantId = request.TenantId.Value;
        }
        else
        {
            return BadRequest(ApiResponse<AIConverseResponse>.FailureResponse(
                new List<string> { "TenantId is required for a shared-gateway bot credential." }));
        }

        var conversationId = string.IsNullOrWhiteSpace(request.ConversationId)
            ? Guid.NewGuid().ToString()
            : request.ConversationId;

        var context = _conversationContextStore.GetOrCreate(tenantId, conversationId, request.Channel);
        var orchestratorResult = await _aiOrchestrator.HandleTurnAsync(context, request.Message);

        var response = new AIConverseResponse
        {
            ConversationId = conversationId,
            Message = orchestratorResult.Message,
            ConversationEnded = orchestratorResult.ConversationEnded
        };

        return Ok(ApiResponse<AIConverseResponse>.SuccessResponse(response));
    }
}
