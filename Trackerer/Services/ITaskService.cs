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

    /// <summary>
    /// Retires a task without losing history: marks it inactive so it stops appearing in the
    /// daily checklist and challenge task list, but its past <see cref="TaskCompletion"/> rows
    /// (and therefore its XP/streak/statistics contribution) stay exactly as they were.
    /// </summary>
    Task<bool> ArchiveTaskAsync(int taskId);

    /// <summary>
    /// Permanently removes a task AND every completion record for it — this is the "wipe it
    /// out entirely" option, as opposed to <see cref="ArchiveTaskAsync"/> which keeps history.
    /// Note this does not retroactively recompute past days' aggregated stats (DailyProgress
    /// totals already written stay as they were) — only future computations exclude the task.
    /// </summary>
    Task<bool> DeleteTaskCompletelyAsync(int taskId);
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

    /// <summary>
    /// Records one completed Pomodoro repeat for the given task/day. Once
    /// <see cref="Models.ChallengeTask.PomodoroRepeats"/> is reached the task itself becomes
    /// complete and XP is awarded (once) — same as <see cref="MarkTaskCompleteAsync"/> for a
    /// Standard task. Safe to call more times than the target; extra calls are no-ops. Returns
    /// the new repeats-completed count.
    /// </summary>
    Task<int> CompletePomodoroRepeatAsync(int taskId, DateTime date);

    /// <summary>
    /// Adds one partial amount to today's running total for a Quantity task (e.g. logging
    /// 0.5, then 1.5, then 1 toward a 3L target). Completes the task and awards XP (once) the
    /// moment the total reaches <see cref="Models.ChallengeTask.QuantityTarget"/>. Returns the new total.
    /// </summary>
    Task<double> AddQuantityAsync(int taskId, DateTime date, double amount);

    /// <summary>
    /// Removes one previously logged amount (by its position in today's log) and recomputes
    /// the total, un-completing the task (and reversing its XP) if the total drops back below
    /// target. Returns the new total.
    /// </summary>
    Task<double> RemoveQuantityLogEntryAsync(int taskId, DateTime date, int amountIndex);

    Task<List<TaskCompletion>> GetTodayCompletionsAsync(int challengeId);
    Task<List<TaskCompletion>> GetCompletionsForDateAsync(int challengeId, DateTime date);
    Task<bool> IsTaskCompletedAsync(int taskId, DateTime date);
}
