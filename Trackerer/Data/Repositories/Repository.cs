using System.Linq.Expressions;
using SQLite;

namespace Trackerer.Data.Repositories;

public class Repository<T> : IRepository<T> where T : class, new()
{
    protected readonly SQLiteAsyncConnection _database;
    private readonly TrackererDbContext _context;

    public Repository(TrackererDbContext context)
    {
        _context = context;
        _database = context.Database;
    }

    /// <summary>
    /// Awaits the (one-time) table-creation task before any query runs. Without this, a
    /// query that races the async CreateTableAsync calls throws "no such table" — this is
    /// what originally crashed the app on first launch.
    /// </summary>
    protected Task EnsureInitializedAsync() => _context.EnsureInitializedAsync();

    public virtual async Task<List<T>> GetAllAsync()
    {
        await EnsureInitializedAsync();
        return await _database.Table<T>().ToListAsync();
    }

    public virtual async Task<T?> GetByIdAsync(int id)
    {
        await EnsureInitializedAsync();
        return await _database.FindAsync<T>(id);
    }

    public virtual async Task<List<T>> GetAsync(Expression<Func<T, bool>> predicate)
    {
        await EnsureInitializedAsync();
        return await _database.Table<T>().Where(predicate).ToListAsync();
    }

    public virtual async Task<T?> GetFirstOrDefaultAsync(Expression<Func<T, bool>> predicate)
    {
        await EnsureInitializedAsync();
        return await _database.Table<T>().Where(predicate).FirstOrDefaultAsync();
    }

    public virtual async Task<int> InsertAsync(T entity)
    {
        await EnsureInitializedAsync();
        return await _database.InsertAsync(entity);
    }

    public virtual async Task<int> UpdateAsync(T entity)
    {
        await EnsureInitializedAsync();
        return await _database.UpdateAsync(entity);
    }

    public virtual async Task<int> DeleteAsync(T entity)
    {
        await EnsureInitializedAsync();
        return await _database.DeleteAsync(entity);
    }

    public virtual async Task<int> DeleteByIdAsync(int id)
    {
        var entity = await GetByIdAsync(id);
        if (entity == null) return 0;
        return await DeleteAsync(entity);
    }

    public virtual async Task<int> CountAsync()
    {
        await EnsureInitializedAsync();
        return await _database.Table<T>().CountAsync();
    }

    public virtual async Task<int> CountAsync(Expression<Func<T, bool>> predicate)
    {
        await EnsureInitializedAsync();
        return await _database.Table<T>().Where(predicate).CountAsync();
    }
}
