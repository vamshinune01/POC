using System.Text.Json;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Application.Services.AITools;
using RestaurantBotPOC.Contracts.Platform;

namespace RestaurantBotPOC.Application.Services.AI;

/// <summary>
/// Minimal, provider-neutral IAIOrchestrator (Phase 3 Step 5.4). This is deliberately NOT natural
/// language understanding - no LLM provider has been chosen yet (Sec 44 of the frozen
/// architecture explicitly defers that decision), and building a fake NLU layer here would
/// misrepresent what the system does. What this proves out end-to-end is the mechanism a real
/// provider-backed orchestrator will plug into: conversation context, tool registry lookup, and
/// tenant-scoped tool invocation. It understands one explicit protocol - a JSON object with a
/// "tool" name and an "arguments" object - and otherwise returns the caller's available tools so
/// a client can discover what it can ask for. Swap this implementation out (DI registration only)
/// once a real provider is selected; IAIOrchestrator/IConversationContext do not need to change.
/// </summary>
public class RuleBasedAIOrchestrator : IAIOrchestrator
{
    private readonly IToolRegistry _toolRegistry;
    private readonly ILogger<RuleBasedAIOrchestrator> _logger;

    public RuleBasedAIOrchestrator(IToolRegistry toolRegistry, ILogger<RuleBasedAIOrchestrator> logger)
    {
        _toolRegistry = toolRegistry;
        _logger = logger;
    }

    public async Task<AIOrchestratorResponse> HandleTurnAsync(
        IConversationContext context,
        string userMessage,
        CancellationToken cancellationToken = default)
    {
        context.AddMessage("user", userMessage);

        string reply;
        try
        {
            var envelope = JsonSerializer.Deserialize<ToolInvocationEnvelope>(userMessage, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            reply = envelope?.Tool is { Length: > 0 }
                ? await InvokeToolAsync(context, envelope, cancellationToken)
                : BuildCapabilityReply(context);
        }
        catch (JsonException)
        {
            reply = BuildCapabilityReply(context);
        }
        catch (InvalidOperationException ex)
        {
            // Unknown tool name, or a tenant-guard mismatch surfaced by the tool itself.
            _logger.LogWarning(ex, "AI tool invocation failed for tenant {TenantId}.", context.TenantId);
            reply = AIToolResult.Failure(ex.Message);
        }

        context.AddMessage("assistant", reply);
        return new AIOrchestratorResponse(reply, ConversationEnded: false);
    }

    private async Task<string> InvokeToolAsync(IConversationContext context, ToolInvocationEnvelope envelope, CancellationToken cancellationToken)
    {
        var argumentsJson = envelope.Arguments.ValueKind == JsonValueKind.Undefined
            ? "{}"
            : envelope.Arguments.GetRawText();

        return await _toolRegistry.InvokeAsync(envelope.Tool!, context.TenantId, argumentsJson, cancellationToken);
    }

    private string BuildCapabilityReply(IConversationContext context)
    {
        var tools = _toolRegistry.GetTools(RestaurantBotPOC.Contracts.Common.IndustryIds.Restaurant);
        return JsonSerializer.Serialize(new
        {
            success = true,
            message = "Send {\"tool\":\"<name>\",\"arguments\":{...}} to invoke a capability.",
            availableTools = tools
        });
    }

    private record ToolInvocationEnvelope(string? Tool, JsonElement Arguments);
}
