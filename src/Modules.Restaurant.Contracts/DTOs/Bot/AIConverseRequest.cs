namespace Modules.Restaurant.Contracts.DTOs.Bot;

/// <summary>
/// One conversational turn sent to the AI orchestrator (Phase 3 Step 5.4).
/// </summary>
public class AIConverseRequest
{
    /// <summary>
    /// Required only when the caller holds a shared-gateway bot credential (tenant not yet
    /// resolved). Ignored - and cross-checked, not trusted - when a tenant-bound credential has
    /// already established tenant context, mirroring BotSessionRequest.TenantId.
    /// </summary>
    public Guid? TenantId { get; set; }

    /// <summary>
    /// Groups turns into one conversation. A new id starts a new conversation.
    /// </summary>
    public string? ConversationId { get; set; }

    public string Channel { get; set; } = "Chat";

    public string Message { get; set; } = string.Empty;
}
