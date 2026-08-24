using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.Platform;

namespace Platform.Application.Services.AI;

/// <summary>
/// Real IAIOrchestrator implementation backed by Google's Gemini API (function calling / tool
/// use), Phase 3 Step 5.4 completed. Registered in place of RuleBasedAIOrchestrator whenever
/// GeminiSettings:ApiKey is configured - see ServiceCollectionExtensions.AddPlatformModuleServices.
/// RuleBasedAIOrchestrator stays as the fallback (no key configured) and is what the existing test
/// suite exercises, so this class was validated against the real API independently rather than by
/// changing those tests.
///
/// Deliberately owns its entire tool-calling loop internally rather than splitting out a thinner
/// "model adapter" interface underneath IAIOrchestrator: with only one real provider built so far,
/// guessing the right shared shape between Gemini's function-calling format and some future
/// provider's (which may differ in real ways - Gemini's reasoning models require echoing back a
/// thoughtSignature per turn, for instance) is speculative. IAIOrchestrator itself is the swap
/// point - implementing a second provider later is a new class and one DI registration change,
/// nothing else in the system moves.
/// </summary>
public class GeminiAIOrchestrator : IAIOrchestrator
{
    private const int MaxToolCallIterations = 5;

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private const string SystemInstruction =
        "You are a helpful ordering assistant for a restaurant on this platform. You must use the " +
        "provided tools to look up real menu information, add items to the cart, and place orders - " +
        "never invent menu items, prices, or order confirmations yourself. If a tool call fails, tell " +
        "the customer clearly rather than guessing what might have happened. Keep responses concise " +
        "and conversational, suitable for a chat or voice channel.";

    private readonly HttpClient _httpClient;
    private readonly IToolRegistry _toolRegistry;
    private readonly ILogger<GeminiAIOrchestrator> _logger;
    private readonly string _model;
    private readonly string _apiKey;

    public GeminiAIOrchestrator(
        HttpClient httpClient, IToolRegistry toolRegistry, IConfiguration configuration, ILogger<GeminiAIOrchestrator> logger)
    {
        _httpClient = httpClient;
        _toolRegistry = toolRegistry;
        _logger = logger;
        _model = configuration["GeminiSettings:Model"] ?? "gemini-3.6-flash";
        _apiKey = configuration["GeminiSettings:ApiKey"]
            ?? throw new InvalidOperationException("GeminiSettings:ApiKey is missing - GeminiAIOrchestrator should not be registered without it.");
    }

    public async Task<AIOrchestratorResponse> HandleTurnAsync(
        IConversationContext context, string userMessage, CancellationToken cancellationToken = default)
    {
        var tools = _toolRegistry.GetTools(IndustryIds.Restaurant);

        var contents = new List<GeminiContent>();
        foreach (var historyMessage in context.History)
        {
            contents.Add(new GeminiContent
            {
                Role = historyMessage.Role == "assistant" ? "model" : "user",
                Parts = new List<GeminiPart> { new() { Text = historyMessage.Content } }
            });
        }
        contents.Add(new GeminiContent { Role = "user", Parts = new List<GeminiPart> { new() { Text = userMessage } } });

        string finalText;
        try
        {
            finalText = await RunToolCallLoopAsync(contents, tools, context.TenantId, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Gemini orchestration failed for TenantId={TenantId}, ConversationId={ConversationId}.", context.TenantId, context.ConversationId);
            finalText = "Sorry, I'm having trouble right now - please try again in a moment.";
        }

        context.AddMessage("user", userMessage);
        context.AddMessage("assistant", finalText);

        return new AIOrchestratorResponse(finalText, ConversationEnded: false);
    }

    private async Task<string> RunToolCallLoopAsync(
        List<GeminiContent> contents, IReadOnlyCollection<ToolDescriptor> tools, Guid tenantId, CancellationToken cancellationToken)
    {
        var toolDeclarations = tools.Count == 0
            ? null
            : new List<GeminiToolDeclaration>
            {
                new()
                {
                    FunctionDeclarations = tools.Select(t => new GeminiFunctionDeclaration
                    {
                        Name = t.Name,
                        Description = t.Description,
                        Parameters = JsonDocument.Parse(t.ParametersJsonSchema).RootElement.Clone()
                    }).ToList()
                }
            };

        for (var iteration = 0; iteration < MaxToolCallIterations; iteration++)
        {
            var request = new GeminiRequest
            {
                Contents = contents,
                Tools = toolDeclarations,
                SystemInstruction = new GeminiContent { Role = "user", Parts = new List<GeminiPart> { new() { Text = SystemInstruction } } }
            };

            var response = await CallGenerateContentAsync(request, cancellationToken);

            if (response.PromptFeedback?.BlockReason != null)
            {
                _logger.LogWarning("Gemini blocked the request: {BlockReason}.", response.PromptFeedback.BlockReason);
                return "I can't help with that request.";
            }

            var candidate = response.Candidates?.FirstOrDefault();
            var modelContent = candidate?.Content;
            if (modelContent == null)
            {
                _logger.LogWarning("Gemini returned no candidate content (finishReason={FinishReason}).", candidate?.FinishReason);
                return "Sorry, I couldn't come up with a response - please try again.";
            }

            var functionCallParts = modelContent.Parts.Where(p => p.FunctionCall != null).ToList();
            if (functionCallParts.Count == 0)
            {
                // No tool call - this is the final answer.
                return string.Concat(modelContent.Parts.Where(p => p.Text != null).Select(p => p.Text));
            }

            // Echo the model's own turn back verbatim (including thoughtSignature) before adding
            // the tool results, exactly as Gemini's API requires for multi-step tool calling.
            contents.Add(modelContent);

            var functionResponseParts = new List<GeminiPart>();
            foreach (var part in functionCallParts)
            {
                var call = part.FunctionCall!;
                string resultJson;
                try
                {
                    resultJson = await _toolRegistry.InvokeAsync(call.Name, tenantId, call.Args.GetRawText(), cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex, "Tool invocation failed: {ToolName} for TenantId={TenantId}.", call.Name, tenantId);
                    resultJson = "{\"success\":false,\"message\":\"The tool call failed.\"}";
                }

                functionResponseParts.Add(new GeminiPart
                {
                    FunctionResponse = new GeminiFunctionResponse
                    {
                        Name = call.Name,
                        Id = call.Id,
                        Response = JsonDocument.Parse(resultJson).RootElement.Clone()
                    }
                });
            }

            contents.Add(new GeminiContent { Role = "user", Parts = functionResponseParts });
        }

        _logger.LogWarning("Gemini tool-call loop hit the {MaxIterations}-iteration safety cap without a final answer.", MaxToolCallIterations);
        return "Sorry, that request is taking too many steps to complete - please try rephrasing it.";
    }

    private async Task<GeminiResponse> CallGenerateContentAsync(GeminiRequest request, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(request, JsonOptions);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        using var httpResponse = await _httpClient.PostAsync($"v1beta/models/{_model}:generateContent?key={_apiKey}", content, cancellationToken);
        var responseBody = await httpResponse.Content.ReadAsStringAsync(cancellationToken);

        if (!httpResponse.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Gemini API returned {(int)httpResponse.StatusCode}: {responseBody}");
        }

        return JsonSerializer.Deserialize<GeminiResponse>(responseBody, JsonOptions)
            ?? throw new InvalidOperationException("Gemini API returned an empty response body.");
    }
}
