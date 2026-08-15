using RestaurantBotPOC.Contracts.Platform;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements <see cref="IToolRegistry"/> by resolving whatever <see cref="IAITool"/> instances
/// are DI-registered, keyed by name. No provider/LLM code - purely the registration/invocation
/// mechanism described in Phase 3 Step 5.4 ("AI tools are registered by modules").
/// </summary>
public class ToolRegistry : IToolRegistry
{
    private readonly Dictionary<string, IAITool> _toolsByName;

    public ToolRegistry(IEnumerable<IAITool> tools)
    {
        _toolsByName = tools.ToDictionary(t => t.Name);
    }

    public IReadOnlyCollection<ToolDescriptor> GetTools(string industryId)
    {
        return _toolsByName.Values
            .Where(t => t.IndustryId == null || t.IndustryId == industryId)
            .Select(t => new ToolDescriptor(t.Name, t.Description, t.ParametersJsonSchema))
            .ToList();
    }

    public Task<string> InvokeAsync(string toolName, Guid tenantId, string argumentsJson, CancellationToken cancellationToken = default)
    {
        if (!_toolsByName.TryGetValue(toolName, out var tool))
        {
            throw new InvalidOperationException($"Tool '{toolName}' is not registered.");
        }

        return tool.InvokeAsync(tenantId, argumentsJson, cancellationToken);
    }
}
