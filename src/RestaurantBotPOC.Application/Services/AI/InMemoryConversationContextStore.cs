using System.Collections.Concurrent;
using RestaurantBotPOC.Contracts.Platform;

namespace RestaurantBotPOC.Application.Services.AI;

/// <summary>
/// Process-local conversation store (Phase 3 Step 5.4 minimal implementation). Conversations do
/// not survive a restart or span instances - acceptable for now per the cost-discipline rule
/// against premature caching infrastructure (Sec 18); replace with a persisted/distributed store
/// if that becomes a real requirement.
/// </summary>
public class InMemoryConversationContextStore : IConversationContextStore
{
    private readonly ConcurrentDictionary<string, IConversationContext> _conversations = new();

    public IConversationContext GetOrCreate(Guid tenantId, string conversationId, string channel)
    {
        var key = $"{tenantId:N}:{conversationId}";
        return _conversations.GetOrAdd(key, _ => new ConversationContext(tenantId, conversationId, channel));
    }
}
