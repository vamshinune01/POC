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
/// AI-callable tool: checks out the customer's current cart and creates the order.
/// IBotOrderingService.PlaceOrderAsync already emits the OrderCreatedEvent that drives
/// audit/metering/notification (Application/Events/Handlers) - this tool records its own
/// AI-tool-invocation audit/usage on top, matching the pattern in SearchMenuTool/AddToCartTool.
/// </summary>
public class CreateOrderTool : IAITool
{
    private readonly IBotOrderingService _botOrderingService;
    private readonly IAuditService _auditService;
    private readonly IUsageMeter _usageMeter;
    private readonly ITenantContext _tenantContext;

    public CreateOrderTool(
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

    public string Name => "create_order";

    public string Description => "Checks out the customer's cart and places the order.";

    public string ParametersJsonSchema => """
        {"type":"object","required":["restaurantCustomerId","paymentMethod"],"properties":{
          "restaurantCustomerId":{"type":"string","format":"uuid"},
          "paymentMethod":{"type":"string"}
        }}
        """;

    public string? IndustryId => IndustryIds.Restaurant;

    public async Task<string> InvokeAsync(Guid tenantId, string argumentsJson, CancellationToken cancellationToken = default)
    {
        AIToolTenantGuard.EnsureTenantContext(_tenantContext, tenantId);

        BotCheckoutRequest? args;
        try
        {
            args = JsonSerializer.Deserialize<BotCheckoutRequest>(argumentsJson, JsonOptions.CaseInsensitive);
        }
        catch (JsonException)
        {
            return AIToolResult.Failure("Invalid arguments for create_order.");
        }

        if (args is null || args.RestaurantCustomerId == Guid.Empty || string.IsNullOrWhiteSpace(args.PaymentMethod))
        {
            return AIToolResult.Failure("'restaurantCustomerId' and 'paymentMethod' are required.");
        }

        var result = await _botOrderingService.PlaceOrderAsync(args);

        await _usageMeter.RecordAsync(tenantId, MetricTypes.AiCall, 1, correlationId: Guid.NewGuid().ToString(), cancellationToken: cancellationToken);
        await _auditService.RecordAsync(
            tenantId,
            actorType: "AI",
            actorId: null,
            action: "AiTool.CreateOrder",
            entityType: "Order",
            entityId: null,
            detailsJson: JsonSerializer.Serialize(new { args.RestaurantCustomerId, OrderNumber = result.Data?.OrderNumber }),
            cancellationToken: cancellationToken);

        return result.Success
            ? AIToolResult.Success(result.Data)
            : AIToolResult.Failure(result.Message);
    }
}
