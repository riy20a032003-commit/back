using Microsoft.EntityFrameworkCore;
using Samadhan.API.Models;

namespace Samadhan.API.Data.Repositories;

/// <summary>
/// Repository implementation for Query entity.
/// </summary>
public class QueryRepository : Repository<Query>, IQueryRepository
{
    public QueryRepository(AppDbContext context) : base(context) { }

    /// <summary>Gets all queries for a specific case.</summary>
    public async Task<List<Query>> GetByCaseAsync(int caseId)
        => await _dbSet
            .Where(q => q.CaseId == caseId)
            .OrderByDescending(q => q.RaisedAt)
            .ToListAsync();

    /// <summary>Gets all queries raised by a user.</summary>
    public async Task<List<Query>> GetByUserAsync(int userId)
        => await _dbSet
            .Where(q => q.RaisedBy == userId)
            .OrderByDescending(q => q.RaisedAt)
            .ToListAsync();

    /// <summary>Gets count of open queries.</summary>
    public async Task<int> GetOpenCountAsync()
        => await _dbSet.CountAsync(q => q.Status == "Open");
}