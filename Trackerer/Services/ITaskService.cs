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

    /// <summary>
    /// Marks a task complete for the given day if it isn't already — unlike
    /// <see cref="ToggleTaskCompletionAsync"/>, this never flips an already-complete task
    /// back to incomplete. Used to auto-complete "photo" tasks.
    /// </summary>
    Task<bool> MarkTaskCompleteAsync(int taskId, DateTime date);

    /// <summary>
    /// Marks every active task flagged <see cref="Models.ChallengeTask.AutoCompleteOnPhoto"/>
    /// complete for the given day, if at least one photo exists for that challenge/day.
    /// Safe to call any time — a no-op when there's no photo yet or nothing is flagged.
    /// </summary>
    Task SyncPhotoTaskCompletionsAsync(int challengeId, DateTime date);
    Task<List<TaskCompletion>> GetTodayCompletionsAsync(int challengeId);
    Task<List<TaskCompletion>> GetCompletionsForDateAsync(int challengeId, DateTime date);
    Task<bool> IsTaskCompletedAsync(int taskId, DateTime date);
}
