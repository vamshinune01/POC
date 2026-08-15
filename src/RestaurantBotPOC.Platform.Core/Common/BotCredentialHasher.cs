using System.Security.Cryptography;
using System.Text;

namespace RestaurantBotPOC.Platform.Core.Common;

/// <summary>
/// Computes the lookup hash for bot API keys. Deliberately deterministic (no per-record salt,
/// unlike user passwords): a bot key is a high-entropy random token the platform generates
/// itself, never a human-chosen secret, and callers must be able to look up a credential by
/// hashing the presented key alone - there's no separate identifier (like an email) to look up
/// the record by first, the way password verification works.
/// </summary>
public static class BotCredentialHasher
{
    public static string ComputeHash(string rawKey)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawKey));
        return Convert.ToHexString(bytes);
    }

    public static string GenerateRawKey()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
    }
}
