namespace Modules.Restaurant.Contracts.DTOs.Bot;

public class AIConverseResponse
{
    public string ConversationId { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public bool ConversationEnded { get; set; }
}
