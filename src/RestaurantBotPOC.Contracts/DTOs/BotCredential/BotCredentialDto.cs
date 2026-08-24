namespace Modules.Restaurant.Contracts.DTOs.BotCredential;

/// <summary>
/// Data Transfer Object representing a bot credential's metadata. Never includes the raw key or
/// its hash - the raw key is only ever returned once, at creation time.
/// </summary>
public class BotCredentialDto
{
    public Guid Id { get; set; }
    public Guid? TenantId { get; set; }
    public string Label { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
}
