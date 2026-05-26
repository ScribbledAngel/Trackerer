using System.Linq.Expressions;
using SQLite;

namespace Trackerer.Data.Repositories;

public class Repository<T> : IRepository<T> where T : class, new()
{
    protected readonly SQLiteAsyncConnection _database;

    public Repository(TrackererDbContext context)
    {
        _database = context.Database;
    }

    public virtual async Task<List<T>> GetAllAsync()
    {
        return await _database.Table<T>().ToListAsync();
    }

    public virtual async Task<T?> GetByIdAsync(int id)
    {
        return await _database.FindAsync<T>(id);
    }

    public virtual async Task<List<T>> GetAsync(Expression<Func<T, bool>> predicate)
    {
        return await _database.Table<T>().Where(predicate).ToListAsync();
    }

    public virtual async Task<T?> GetFirstOrDefaultAsync(Expression<Func<T, bool>> predicate)
    {
        return await _database.Table<T>().Where(predicate).FirstOrDefaultAsync();
    }

    public virtual async Task<int> InsertAsync(T entity)
    {
        return await _database.InsertAsync(entity);
    }

    public virtual async Task<int> UpdateAsync(T entity)
    {
        return await _database.UpdateAsync(entity);
    }

    public virtual async Task<int> DeleteAsync(T entity)
    {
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
        return await _database.Table<T>().CountAsync();
    }

    public virtual async Task<int> CountAsync(Expression<Func<T, bool>> predicate)
    {
        return await _database.Table<T>().Where(predicate).CountAsync();
    }
}
