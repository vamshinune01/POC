using System.Text.Json;
using Modules.Restaurant.Application.Interfaces;
using Platform.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Bot;
using RestaurantBotPOC.Contracts.Platform;
using RestaurantBotPOC.Platform.Core.Interfaces;

using Platform.Application.Services.AITools;
namespace Modules.Restaurant.Application.Services.AITools;

/// <summary>
/// AI-callable tool: adds a menu item to the customer's cart, resolving spice level / add-on
/// names the same way the existing bot REST endpoint does (via IBotOrderingService.AddToCartAsync
/// - business rules and tenant/customer ownership checks live there, not duplicated here).
/// </summary>
public class AddToCartTool : IAITool
{
    private readonly IBotOrderingService _botOrderingService;
    private readonly IAuditService _auditService;
    private readonly IUsageMeter _usageMeter;
    private readonly ITenantContext _tenantContext;

    public AddToCartTool(
        IBotOrderingService botOrderingService,
        IAuditService auditService,
        IUsageMeter usageMeter,
        ITenantContext tenantContext)
    {
        _botOrderingService = botOrderingService;
        _auditService = auditService;
        _usageMeter = usageMeter;
        _tenantContext = tenantContext;
    }

    public string Name => "add_to_cart";

    public string Description => "Adds a menu item (with optional spice level and add-ons) to the customer's cart.";

    public string ParametersJsonSchema => """
        {"type":"object","required":["restaurantCustomerId","menuItemId"],"properties":{
          "restaurantCustomerId":{"type":"string","format":"uuid"},
          "menuItemId":{"type":"string","format":"uuid"},
          "quantity":{"type":"integer","default":1},
          "spiceLevelName":{"type":"string"},
          "addOnNames":{"type":"array","items":{"type":"string"}}
        }}
        """;

    public string? IndustryId => IndustryIds.Restaurant;

    public async Task<string> InvokeAsync(Guid tenantId, string argumentsJson, CancellationToken cancellationToken = default)
    {
        AIToolTenantGuard.EnsureTenantContext(_tenantContext, tenantId);

        BotAddToCartRequest? args;
        try
        {
            args = JsonSerializer.Deserialize<BotAddToCartRequest>(argumentsJson, JsonOptions.CaseInsensitive);
        }
        catch (JsonException)
        {
            return AIToolResult.Failure("Invalid arguments for add_to_cart.");
        }

        if (args is null || args.RestaurantCustomerId == Guid.Empty || args.MenuItemId == Guid.Empty)
        {
            return AIToolResult.Failure("'restaurantCustomerId' and 'menuItemId' are required.");
        }

        if (args.Quantity <= 0)
        {
            args.Quantity = 1;
        }

        var result = await _botOrderingService.AddToCartAsync(args);

        await _usageMeter.RecordAsync(tenantId, MetricTypes.AiCall, 1, correlationId: Guid.NewGuid().ToString(), cancellationToken: cancellationToken);
        await _auditService.RecordAsync(
            tenantId,
            actorType: "AI",
            actorId: null,
            action: "AiTool.AddToCart",
            entityType: "Cart",
            entityId: args.RestaurantCustomerId,
            detailsJson: JsonSerializer.Serialize(new { args.MenuItemId, args.Quantity }),
            cancellationToken: cancellationToken);

        return result.Success
            ? AIToolResult.Success(result.Data)
            : AIToolResult.Failure(result.Message);
    }
}
