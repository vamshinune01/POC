namespace RestaurantBotPOC.Contracts.Platform;

/// <summary>
/// Retrieves or creates the <see cref="IConversationContext"/> for one conversation, scoped to a
/// tenant so one tenant's conversation id can never resolve another tenant's history.
/// </summary>
public interface IConversationContextStore
{
    IConversationContext GetOrCreate(Guid tenantId, string conversationId, string channel);
}
