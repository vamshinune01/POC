namespace RestaurantBotPOC.Contracts.Platform;

public record AIOrchestratorResponse(string Message, bool ConversationEnded);

/// <summary>
/// Runs one conversation turn: given context and a new user message, decides whether to call a
/// tool (via <see cref="IToolRegistry"/>) and returns the reply. No provider implementation yet -
/// this is a contract only, per Phase 2 Step 2.6.
/// </summary>
public interface IAIOrchestrator
{
    Task<AIOrchestratorResponse> HandleTurnAsync(IConversationContext context, string userMessage, CancellationToken cancellationToken = default);
}
