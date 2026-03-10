using Microsoft.EntityFrameworkCore;
using Samadhan.API.Models;

namespace Samadhan.API.Data.Repositories;

/// <summary>
/// Repository for User entity with specialized queries.
/// </summary>
public class UserRepository : Repository<User>, IUserRepository
{
    public UserRepository(AppDbContext context) : base(context) { }

    /// <summary>
    /// Gets user by email address.
    /// </summary>
    public async Task<User?> GetByEmailAsync(string email)
        => await _dbSet.FirstOrDefaultAsync(u => u.Email == email.ToLower());

    /// <summary>
    /// Gets all users with a specific role.
    /// </summary>
    public async Task<List<User>> GetByRoleAsync(string role)
        => await _dbSet.Where(u => u.Role == role).ToListAsync();

    /// <summary>
    /// Checks if email already exists.
    /// </summary>
    public async Task<bool> EmailExistsAsync(string email)
        => await _dbSet.AnyAsync(u => u.Email == email.ToLower());
}