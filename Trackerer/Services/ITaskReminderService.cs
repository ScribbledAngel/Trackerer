using Trackerer.Models;

namespace Trackerer.Services;

public interface ITaskReminderService
{
    /// <summary>Checks (and if needed, prompts for) notification permission. Returns whether it's granted.</summary>
    Task<bool> RequestPermissionAsync();

    /// <summary>
    /// (Re)schedules the daily reminder for this task based on its current
    /// <see cref="ChallengeTask.ReminderEnabled"/>/<see cref="ChallengeTask.ReminderMinuteOfDay"/>
    /// values — always cancels any previously scheduled reminder for the task first, so this is
    /// safe to call every time a task is created or edited, whether or not the reminder changed.
    /// If the reminder is disabled or permission is denied, this just leaves it cancelled.
    /// </summary>
    Task ScheduleTaskReminderAsync(ChallengeTask task);

    /// <summary>Cancels any scheduled reminder for a task (e.g. on archive/delete).</summary>
    Task CancelTaskReminderAsync(int taskId);
}
