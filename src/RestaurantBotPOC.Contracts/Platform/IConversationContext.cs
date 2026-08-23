namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// A single turn's worth of conversational context, industry-agnostic. Carries identity and
/// history only - no reference to any industry module's own session/order concepts.
/// </summary>
public interface IConversationContext
{
    Guid TenantId { get; }

    string ConversationId { get; }

    string Channel { get; }

    IReadOnlyList<ConversationMessage> History { get; }

    /// <summary>
    /// Appends one message to conversation history. Called by the orchestrator as a turn
    /// progresses; no implementation existed to call this until Phase 3's orchestrator was built.
    /// </summary>
    void AddMessage(string role, string content);
}

/// <summary>
/// One message in a conversation history.
/// </summary>
public record ConversationMessage(string Role, string Content, DateTime TimestampUtc);
