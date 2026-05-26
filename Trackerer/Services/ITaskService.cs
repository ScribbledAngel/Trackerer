using Trackerer.Models;

namespace Trackerer.Services;

public interface ITaskService
{
    Task<List<ChallengeTask>> GetTasksForChallengeAsync(int challengeId);
    Task<List<ChallengeTask>> GetActiveTasksAsync(int challengeId);
    Task<ChallengeTask?> GetTaskByIdAsync(int taskId);
    Task<int> CreateTaskAsync(ChallengeTask task);
    Task<int> UpdateTaskAsync(ChallengeTask task);
    Task<int> DeleteTaskAsync(int taskId);
    Task<bool> ToggleTaskCompletionAsync(int taskId, DateTime date);
    Task<List<TaskCompletion>> GetTodayCompletionsAsync(int challengeId);
    Task<List<TaskCompletion>> GetCompletionsForDateAsync(int challengeId, DateTime date);
    Task<bool> IsTaskCompletedAsync(int taskId, DateTime date);
}
