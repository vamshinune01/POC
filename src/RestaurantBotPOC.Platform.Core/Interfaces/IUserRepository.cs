using RestaurantBotPOC.Platform.Core.Entities;

namespace RestaurantBotPOC.Platform.Core.Interfaces;

/// <summary>
/// Defines database operations specific to User entities.
/// </summary>
public interface IUserRepository : IGenericRepository<User>
{
    /// <summary>
    /// Retrieves a user by their email address, including their role.
    /// </summary>
    Task<User?> GetByEmailWithRoleAsync(string email);

    /// <summary>
    /// Retrieves a user by their username, including their role.
    /// </summary>
    Task<User?> GetByUsernameWithRoleAsync(string username);

    /// <summary>
    /// Checks if a user with the specified email address already exists.
    /// </summary>
    Task<bool> ExistsByEmailAsync(string email);
}
