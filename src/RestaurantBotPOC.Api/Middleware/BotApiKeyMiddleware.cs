using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Contracts.Common;

namespace RestaurantBotPOC.Api.Middleware;

/// <summary>
/// Middleware to intercept and validate X-Bot-Api-Key headers for all bot integration endpoints under /api/bot.
/// </summary>
public class BotApiKeyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IConfiguration _configuration;
    private readonly ILogger<BotApiKeyMiddleware> _logger;

    public BotApiKeyMiddleware(
        RequestDelegate next,
        IConfiguration configuration,
        ILogger<BotApiKeyMiddleware> logger)
    {
        _next = next;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path;
        if (path.StartsWithSegments("/api/bot"))
        {
            var expectedKey = _configuration["BotIntegration:ApiKey"];
            if (string.IsNullOrEmpty(expectedKey))
            {
                _logger.LogError("Bot Integration Api Key is missing in appsettings.json.");
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                context.Response.ContentType = "application/json";
                
                var err = new BaseResponse
                {
                    Success = false,
                    Message = "Internal Server Configuration Error.",
                    Errors = new List<string> { "API Key configuration is missing on the server." }
                };
                
                await context.Response.WriteAsync(JsonSerializer.Serialize(err, new JsonSerializerOptions 
                { 
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
                }));
                return;
            }

            if (!context.Request.Headers.TryGetValue("X-Bot-Api-Key", out var extractedKey) || extractedKey != expectedKey)
            {
                _logger.LogWarning("Unauthorized bot access attempt. Invalid or missing X-Bot-Api-Key header.");
                context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                context.Response.ContentType = "application/json";
                
                var err = new BaseResponse
                {
                    Success = false,
                    Message = "Unauthorized.",
                    Errors = new List<string> { "Invalid or missing X-Bot-Api-Key header." }
                };
                
                await context.Response.WriteAsync(JsonSerializer.Serialize(err, new JsonSerializerOptions 
                { 
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
                }));
                return;
            }
        }

        await _next(context);
    }
}
