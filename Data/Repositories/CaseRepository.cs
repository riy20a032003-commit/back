using Microsoft.EntityFrameworkCore;
using Samadhan.API.Models;

namespace Samadhan.API.Data.Repositories;

/// <summary>
/// Repository for Case entity with specialized queries.
/// </summary>
public interface ICaseRepository : IRepository<Case>
{
    Task<List<Case>> GetByStatusAsync(string status);
    Task<List<Case>> GetByUserIdAsync(int userId);
    Task<Case?> GetWithDetailsAsync(int id);
}

public class CaseRepository : Repository<Case>, ICaseRepository
{
    public CaseRepository(AppDbContext context) : base(context) { }

    /// <summary>
    /// Gets cases filtered by status.
    /// </summary>
    public async Task<List<Case>> GetByStatusAsync(string status)
        => await _dbSet.Where(c => c.Status == status).ToListAsync();

    /// <summary>
    /// Gets cases where user is buyer or seller.
    /// </summary>
    public async Task<List<Case>> GetByUserIdAsync(int userId)
        => await _dbSet
            .Where(c => c.BuyerId == userId || c.SellerId == userId)
            .OrderByDescending(c => c.FiledAt)
            .ToListAsync();

    /// <summary>
    /// Gets case with related queries and history.
    /// </summary>
    public async Task<Case?> GetWithDetailsAsync(int id)
        => await _dbSet
            .Include(c => c.Queries)
            .Include(c => c.History)
            .FirstOrDefaultAsync(c => c.Id == id);
}