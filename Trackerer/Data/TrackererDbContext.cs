using SQLite;
using Trackerer.Models;

namespace Trackerer.Data;

public class TrackererDbContext
{
    private readonly SQLiteAsyncConnection _database;
    private readonly Task _initializationTask;

    public TrackererDbContext(string dbPath)
    {
        _database = new SQLiteAsyncConnection(dbPath);
        // Kick off table creation immediately, but don't block the constructor on it — the
        // task is awaited (cheaply, since it's already running/finished) by every repository
        // call via EnsureInitializedAsync before it touches the database.
        _initializationTask = InitializeAsync();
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
        await _database.CreateTableAsync<PRType>();
        await _database.CreateTableAsync<ComparisonMetricType>();
        await _database.CreateTableAsync<ComparisonMetricValue>();
        await _database.CreateTableAsync<PREntry>();
        await _database.CreateTableAsync<PhotoAlignment>();
        await _database.CreateTableAsync<TimelapseSettings>();
    }

    /// <summary>
    /// Awaits the one-time table-creation task. Safe to call from every repository method —
    /// once initialization has completed this returns instantly.
    /// </summary>
    public Task EnsureInitializedAsync() => _initializationTask;

    public SQLiteAsyncConnection Database => _database;
}
