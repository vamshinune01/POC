namespace RestaurantBotPOC.Application.Interfaces;

/// <summary>
/// Defines cryptographic operations for hashing and verifying passwords.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>
    /// Hashes a plain-text password using a cryptographic salt.
    /// </summary>
    /// <param name="password">The plain-text password to hash.</param>
    /// <param name="salt">When this method returns, contains the salt used in hashing.</param>
    /// <returns>The hashed password.</returns>
    string HashPassword(string password, out string salt);

    /// <summary>
    /// Verifies if a plain-text password matches a previously generated hash and salt.
    /// </summary>
    /// <param name="password">The plain-text password to verify.</param>
    /// <param name="hash">The stored hash to compare against.</param>
    /// <param name="salt">The salt used to generate the stored hash.</param>
    /// <returns>True if the password is valid, otherwise false.</returns>
    bool VerifyPassword(string password, string hash, string salt);
}
