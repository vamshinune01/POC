namespace Modules.Restaurant.Contracts.DTOs.BotCredential;

/// <summary>
/// Server response payload returned once, immediately after creating a bot credential. The raw
/// key is never retrievable again after this response - only its hash is stored.
/// </summary>
public class CreateBotCredentialResponse
{
    public Guid Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public string RawKey { get; set; } = string.Empty;
}
