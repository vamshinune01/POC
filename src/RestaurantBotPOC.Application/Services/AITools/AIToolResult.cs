using System.Text.Json;

namespace RestaurantBotPOC.Application.Services.AITools;

/// <summary>
/// Every IAITool returns a plain string (Sec 12, rule 9: "returns a safe result") so the
/// orchestrator never needs to know a tool's concrete return type. This wraps that string as a
/// small JSON envelope so a caller (or a future LLM) can distinguish success from failure without
/// parsing free text.
/// </summary>
public static class AIToolResult
{
    public static string Success<T>(T? data) =>
        JsonSerializer.Serialize(new { success = true, data });

    public static string Failure(string? message) =>
        JsonSerializer.Serialize(new { success = false, message = message ?? "The operation failed." });
}
