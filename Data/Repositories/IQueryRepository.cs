using Samadhan.API.Models;

namespace Samadhan.API.Data.Repositories;

/// <summary>
/// Repository interface for Query entity with specialized queries.
/// </summary>
public interface IQueryRepository : IRepository<Query>
{
    /// <summary>Gets all queries for a specific case.</summary>
    Task<List<Query>> GetByCaseAsync(int caseId);

    /// <summary>Gets all queries raised by a user.</summary>
    Task<List<Query>> GetByUserAsync(int userId);

    /// <summary>Gets count of open queries.</summary>
    Task<int> GetOpenCountAsync();
}
