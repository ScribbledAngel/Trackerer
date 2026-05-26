using SQLite;
using Trackerer.Models;

namespace Trackerer.Data;

public class TrackererDbContext
{
    private readonly SQLiteAsyncConnection _database;

    public TrackererDbContext(string dbPath)
    {
        _database = new SQLiteAsyncConnection(dbPath);
    }

    public async Task InitializeAsync()
    {
        await _database.CreateTableAsync<Challenge>();
        await _database.CreateTableAsync<ChallengeTask>();
        await _database.CreateTableAsync<DailyProgress>();
        await _database.CreateTableAsync<TaskCompletion>();
        await _database.CreateTableAsync<Photo>();
        await _database.CreateTableAsync<UserProgress>();
        await _database.CreateTableAsync<Achievement>();
    }

    public SQLiteAsyncConnection Database => _database;
}
