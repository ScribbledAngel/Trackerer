using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public interface ITaskCompletionRepository : IRepository<TaskCompletion>
{
    Task<List<TaskCompletion>> GetCompletionsForDateAsync(DateTime date, int challengeId);
    Task<TaskCompletion?> GetCompletionAsync(int taskId, DateTime date);
    Task<List<TaskCompletion>> GetCompletionsForTaskAsync(int taskId);
    Task<List<TaskCompletion>> GetCompletionsForDateRangeAsync(DateTime startDate, DateTime endDate, int challengeId);
}
