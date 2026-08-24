using System.Text.Json;
using Modules.Restaurant.Application.Interfaces;
using Platform.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.Platform;
using RestaurantBotPOC.Platform.Core.Interfaces;

using Platform.Application.Services.AITools;
namespace Modules.Restaurant.Application.Services.AITools;

/// <summary>
/// AI-callable tool: searches the tenant's menu by keyword. Follows the AI tool rules in
/// Phase_by_Phase_Implementation_Specification_v2.0.md Sec 12 - validate args, resolve/confirm
/// tenant, delegate to an existing Application service (no direct DB access), audit, meter,
/// return a safe result.
/// </summary>
public class SearchMenuTool : IAITool
{
    private readonly IBotOrderingService _botOrderingService;
    private readonly IAuditService _auditService;
    private readonly IUsageMeter _usageMeter;
    private readonly ITenantContext _tenantContext;

    public SearchMenuTool(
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

    public string Name => "search_menu";

    public string Description => "Searches the restaurant's menu items by keyword.";

    public string ParametersJsonSchema => """{"type":"object","required":["query"],"properties":{"query":{"type":"string"}}}""";

    public string? IndustryId => IndustryIds.Restaurant;

    public async Task<string> InvokeAsync(Guid tenantId, string argumentsJson, CancellationToken cancellationToken = default)
    {
        AIToolTenantGuard.EnsureTenantContext(_tenantContext, tenantId);

        SearchMenuArguments? args;
        try
        {
            args = JsonSerializer.Deserialize<SearchMenuArguments>(argumentsJson, JsonOptions.CaseInsensitive);
        }
        catch (JsonException)
        {
            return AIToolResult.Failure("Invalid arguments: expected a JSON object with a 'query' string.");
        }

        if (args is null || string.IsNullOrWhiteSpace(args.Query))
        {
            return AIToolResult.Failure("The 'query' argument is required.");
        }

        var result = await _botOrderingService.SearchMenuAsync(tenantId, args.Query);

        await _usageMeter.RecordAsync(tenantId, MetricTypes.AiCall, 1, correlationId: Guid.NewGuid().ToString(), cancellationToken: cancellationToken);
        await _auditService.RecordAsync(
            tenantId,
            actorType: "AI",
            actorId: null,
            action: "AiTool.SearchMenu",
            entityType: "MenuItem",
            entityId: null,
            detailsJson: JsonSerializer.Serialize(new { args.Query, ResultCount = result.Data?.Count ?? 0 }),
            cancellationToken: cancellationToken);

        return result.Success
            ? AIToolResult.Success(result.Data)
            : AIToolResult.Failure(result.Message);
    }

    private record SearchMenuArguments(string? Query);
}
