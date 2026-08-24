using System.Text.Json;

namespace Platform.Application.Services.AITools;

public static class JsonOptions
{
    public static readonly JsonSerializerOptions CaseInsensitive = new()
    {
        PropertyNameCaseInsensitive = true
    };
}
