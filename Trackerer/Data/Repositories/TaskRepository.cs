using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public class TaskRepository : Repository<ChallengeTask>, ITaskRepository
{
    public TaskRepository(TrackererDbContext context) : base(context)
    {
    }

    public async Task<List<ChallengeTask>> GetTasksForChallengeAsync(int challengeId)
    {
        var tasks = await GetAsync(t => t.ChallengeId == challengeId);
        return tasks.OrderBy(t => t.SortOrder).ToList();
    }

    public async Task<List<ChallengeTask>> GetActiveTasksForChallengeAsync(int challengeId)
    {
        var tasks = await GetAsync(t => t.ChallengeId == challengeId && t.IsActive);
        return tasks.OrderBy(t => t.SortOrder).ToList();
    }
}
