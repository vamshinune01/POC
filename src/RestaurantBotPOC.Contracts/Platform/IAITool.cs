namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// A named, pluggable AI tool an industry module implements and registers via DI. The platform's
/// <see cref="IToolRegistry"/> resolves and invokes it by name without knowing its concrete type.
/// No provider/LLM code here - this is purely the registration/invocation contract.
/// </summary>
public interface IAITool
{
    string Name { get; }

    string Description { get; }

    string ParametersJsonSchema { get; }

    /// <summary>
    /// Gets the industry module this tool belongs to, or null if it's available to any industry.
    /// </summary>
    string? IndustryId { get; }

    Task<string> InvokeAsync(Guid tenantId, string argumentsJson, CancellationToken cancellationToken = default);
}
