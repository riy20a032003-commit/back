namespace Samadhan.API.Data.Repositories;

/// <summary>
/// Generic repository interface for basic CRUD operations.
/// </summary>
/// <typeparam name="T">Entity type</typeparam>
public interface IRepository<T> where T : class
{
    /// <summary>Gets an entity by ID.</summary>
    Task<T?> GetByIdAsync(int id);

    /// <summary>Gets all entities.</summary>
    Task<List<T>> GetAllAsync();

    /// <summary>Finds entities matching the predicate.</summary>
    Task<List<T>> FindAsync(Func<T, bool> predicate);

    /// <summary>Adds a new entity.</summary>
    Task<T> AddAsync(T entity);

    /// <summary>Updates an existing entity.</summary>
    Task<T> UpdateAsync(T entity);

    /// <summary>Deletes an entity by ID.</summary>
    Task<bool> DeleteAsync(int id);

    /// <summary>Saves changes to the database.</summary>
    Task<bool> SaveAsync();
}