using RestaurantBotPOC.Contracts.Platform;

namespace RestaurantBotPOC.Application.Services.AI;

/// <summary>
/// In-process implementation of <see cref="IConversationContext"/>. Deliberately holds no
/// provider-specific state - a real LLM-backed orchestrator can swap in a different
/// IConversationContextStore (e.g. persisted) without changing this interface.
/// </summary>
public class ConversationContext : IConversationContext
{
    private readonly List<ConversationMessage> _history = new();

    public ConversationContext(Guid tenantId, string conversationId, string channel)
    {
        TenantId = tenantId;
        ConversationId = conversationId;
        Channel = channel;
    }

    public Guid TenantId { get; }

    public string ConversationId { get; }

    public string Channel { get; }

    public IReadOnlyList<ConversationMessage> History => _history;

    public void AddMessage(string role, string content)
    {
        _history.Add(new ConversationMessage(role, content, DateTime.UtcNow));
    }
}
