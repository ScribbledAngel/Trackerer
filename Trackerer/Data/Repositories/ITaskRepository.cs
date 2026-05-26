using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public interface ITaskRepository : IRepository<ChallengeTask>
{
    Task<List<ChallengeTask>> GetTasksForChallengeAsync(int challengeId);
    Task<List<ChallengeTask>> GetActiveTasksForChallengeAsync(int challengeId);
}
