using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;
using Trackerer.Models;

namespace Trackerer.Services;

public class TaskReminderService : ITaskReminderService
{
    public async Task<bool> RequestPermissionAsync()
    {
        if (await LocalNotificationCenter.Current.AreNotificationsEnabled())
        {
            return true;
        }

        return await LocalNotificationCenter.Current.RequestNotificationPermission();
    }

    public async Task ScheduleTaskReminderAsync(ChallengeTask task)
    {
        // Always clear any previously scheduled reminder for this task first — otherwise
        // toggling the reminder off/on or changing its time would leave a stale duplicate
        // notification still firing at the old time.
        await CancelTaskReminderAsync(task.Id);

        if (!task.ReminderEnabled)
        {
            return;
        }

        var granted = await RequestPermissionAsync();
        if (!granted)
        {
            return;
        }

        var notifyTime = DateTimeOffset.Now.Date.AddMinutes(task.ReminderMinuteOfDay);
        if (notifyTime <= DateTimeOffset.Now)
        {
            // That time has already passed today — the first fire is tomorrow, then daily after that.
            notifyTime = notifyTime.AddDays(1);
        }

        var request = new NotificationRequest
        {
            NotificationId = task.Id,
            Title = "75Hard Reminder",
            Description = task.Name,
            Schedule =
            {
                NotifyTime = notifyTime,
                RepeatType = NotificationRepeat.Daily,
            },
        };

        await LocalNotificationCenter.Current.Show(request);
    }

    public Task CancelTaskReminderAsync(int taskId)
    {
        LocalNotificationCenter.Current.Cancel(taskId);
        return Task.CompletedTask;
    }
}
