using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public class TaskCompletionRepository : Repository<TaskCompletion>, ITaskCompletionRepository
{
    public TaskCompletionRepository(TrackererDbContext context) : base(context)
    {
    }

    public async Task<List<TaskCompletion>> GetCompletionsForDateAsync(DateTime date, int challengeId)
    {
        await EnsureInitializedAsync();
        var normalizedDate = date.Date;
        var completions = await _database.QueryAsync<TaskCompletion>(
            @"SELECT tc.* FROM TaskCompletion tc
              INNER JOIN ChallengeTask t ON tc.TaskId = t.Id
              WHERE DATE(tc.Date) = DATE(?) AND t.ChallengeId = ?",
            normalizedDate, challengeId);
        return completions;
    }

    public async Task<TaskCompletion?> GetCompletionAsync(int taskId, DateTime date)
    {
        var normalizedDate = date.Date;
        // NOTE: tc.Date is always stored already normalized to midnight (see TaskService),
        // so we compare it directly. sqlite-net-pcl's LINQ-to-SQL translator can't compile a
        // `.Date` member access inside the predicate itself — that throws NotSupportedException
        // ("Member access failed to compile expression") the moment this runs, which crashed
        // the app the instant a task checkbox was tapped.
        return await GetFirstOrDefaultAsync(tc => tc.TaskId == taskId && tc.Date == normalizedDate);
    }

    public async Task<List<TaskCompletion>> GetCompletionsForTaskAsync(int taskId)
    {
        return await GetAsync(tc => tc.TaskId == taskId);
    }

    public async Task<List<TaskCompletion>> GetCompletionsForDateRangeAsync(DateTime startDate, DateTime endDate, int challengeId)
    {
        await EnsureInitializedAsync();
        var normalizedStart = startDate.Date;
        var normalizedEnd = endDate.Date;
        var completions = await _database.QueryAsync<TaskCompletion>(
            @"SELECT tc.* FROM TaskCompletion tc
              INNER JOIN ChallengeTask t ON tc.TaskId = t.Id
              WHERE DATE(tc.Date) >= DATE(?) AND DATE(tc.Date) <= DATE(?) AND t.ChallengeId = ?",
            normalizedStart, normalizedEnd, challengeId);
        return completions;
    }
}
