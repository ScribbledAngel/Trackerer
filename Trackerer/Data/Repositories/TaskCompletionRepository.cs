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

        // NOTE: this used to be one SQL query using SQLite's DATE() function
        // (`WHERE DATE(tc.Date) = DATE(?)`), but sqlite-net-pcl stores DateTime columns as
        // raw ticks, not ISO8601 text — DATE() on a tick value produces garbage and the
        // WHERE silently matched nothing. No error, just "today's completions" always came
        // back empty, which is why the Dashboard showed "0 tasks completed" even after XP
        // had already been awarded for a real completion. Doing the join/filter in code
        // instead, where the tick-based date comparison actually works.
        var taskIds = (await _database.Table<ChallengeTask>()
                .Where(t => t.ChallengeId == challengeId)
                .ToListAsync())
            .Select(t => t.Id)
            .ToHashSet();
        if (taskIds.Count == 0) return new List<TaskCompletion>();

        var completions = await _database.Table<TaskCompletion>()
            .Where(tc => tc.Date == normalizedDate)
            .ToListAsync();
        return completions.Where(tc => taskIds.Contains(tc.TaskId)).ToList();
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

        // See the comment in GetCompletionsForDateAsync — same DATE()-on-ticks bug, same fix.
        var taskIds = (await _database.Table<ChallengeTask>()
                .Where(t => t.ChallengeId == challengeId)
                .ToListAsync())
            .Select(t => t.Id)
            .ToHashSet();
        if (taskIds.Count == 0) return new List<TaskCompletion>();

        var completions = await _database.Table<TaskCompletion>()
            .Where(tc => tc.Date >= normalizedStart && tc.Date <= normalizedEnd)
            .ToListAsync();
        return completions.Where(tc => taskIds.Contains(tc.TaskId)).ToList();
    }
}
