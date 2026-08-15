namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// Describes one AI-callable tool without binding to any concrete implementation.
/// </summary>
public record ToolDescriptor(string Name, string Description, string ParametersJsonSchema);

/// <summary>
/// Registry of AI-callable tools, keyed by name. An industry module registers its own tools here;
/// the AI orchestrator resolves and invokes them by name without knowing their concrete type.
/// </summary>
public interface IToolRegistry
{
    IReadOnlyCollection<ToolDescriptor> GetTools(string industryId);

    Task<string> InvokeAsync(string toolName, Guid tenantId, string argumentsJson, CancellationToken cancellationToken = default);
}
