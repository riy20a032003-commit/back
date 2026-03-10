using Samadhan.API.Models;

namespace Samadhan.API.Data.Repositories;

/// <summary>
/// Repository interface for User entity with specialized queries.
/// </summary>
public interface IUserRepository : IRepository<User>
{
    /// <summary>Gets user by email address.</summary>
    Task<User?> GetByEmailAsync(string email);

    /// <summary>Gets all users with a specific role.</summary>
    Task<List<User>> GetByRoleAsync(string role);

    /// <summary>Checks if email already exists.</summary>
    Task<bool> EmailExistsAsync(string email);
}