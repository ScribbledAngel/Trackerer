using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public class TaskCompletionRepository : Repository<TaskCompletion>, ITaskCompletionRepository
{
    public TaskCompletionRepository(TrackererDbContext context) : base(context)
    {
    }

    public async Task<List<TaskCompletion>> GetCompletionsForDateAsync(DateTime date, int challengeId)
    {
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
        return await GetFirstOrDefaultAsync(tc => tc.TaskId == taskId && tc.Date.Date == normalizedDate);
    }

    public async Task<List<TaskCompletion>> GetCompletionsForTaskAsync(int taskId)
    {
        return await GetAsync(tc => tc.TaskId == taskId);
    }

    public async Task<List<TaskCompletion>> GetCompletionsForDateRangeAsync(DateTime startDate, DateTime endDate, int challengeId)
    {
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
