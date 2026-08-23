using System.Text.Json;

namespace RestaurantBotPOC.Application.Services.AITools;

internal static class JsonOptions
{
    public static readonly JsonSerializerOptions CaseInsensitive = new()
    {
        PropertyNameCaseInsensitive = true
    };
}
