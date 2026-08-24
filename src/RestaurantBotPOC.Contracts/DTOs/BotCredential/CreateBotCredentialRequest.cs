namespace Modules.Restaurant.Contracts.DTOs.BotCredential;

/// <summary>
/// Model containing parameters required to create a new bot credential.
/// </summary>
public class CreateBotCredentialRequest
{
    public string Label { get; set; } = string.Empty;
}
