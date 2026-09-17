using Trackerer.Data.Repositories;
using Trackerer.Models;

namespace Trackerer.Services;

public class TaskService : ITaskService
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITaskCompletionRepository _taskCompletionRepository;
    private readonly IDailyProgressRepository _dailyProgressRepository;
    private readonly IPhotoRepository _photoRepository;
    private readonly IXpService _xpService;
    private readonly ITaskReminderService _notificationService;

    public TaskService(
        ITaskRepository taskRepository,
        ITaskCompletionRepository taskCompletionRepository,
        IDailyProgressRepository dailyProgressRepository,
        IPhotoRepository photoRepository,
        IXpService xpService,
        ITaskReminderService notificationService)
    {
        _taskRepository = taskRepository;
        _taskCompletionRepository = taskCompletionRepository;
        _dailyProgressRepository = dailyProgressRepository;
        _photoRepository = photoRepository;
        _xpService = xpService;
        _notificationService = notificationService;
    }

    public async Task<List<ChallengeTask>> GetTasksForChallengeAsync(int challengeId)
    {
        return await _taskRepository.GetTasksForChallengeAsync(challengeId);
    }

    public async Task<List<ChallengeTask>> GetActiveTasksAsync(int challengeId)
    {
        return await _taskRepository.GetActiveTasksForChallengeAsync(challengeId);
    }

    public async Task<ChallengeTask?> GetTaskByIdAsync(int taskId)
    {
        return await _taskRepository.GetByIdAsync(taskId);
    }

    public async Task<int> CreateTaskAsync(ChallengeTask task)
    {
        task.CreatedAt = DateTime.Now;
        var id = await _taskRepository.InsertAsync(task);
        await _notificationService.ScheduleTaskReminderAsync(task);
        return id;
    }

    public async Task<int> UpdateTaskAsync(ChallengeTask task)
    {
        var result = await _taskRepository.UpdateAsync(task);
        await _notificationService.ScheduleTaskReminderAsync(task);
        return result;
    }

    public async Task<int> DeleteTaskAsync(int taskId)
    {
        await _notificationService.CancelTaskReminderAsync(taskId);
        return await _taskRepository.DeleteByIdAsync(taskId);
    }

    public async Task<bool> ArchiveTaskAsync(int taskId)
    {
        var task = await _taskRepository.GetByIdAsync(taskId);
        if (task == null) return false;

        task.IsActive = false;
        await _taskRepository.UpdateAsync(task);
        await _notificationService.CancelTaskReminderAsync(taskId);
        return true;
    }

    public async Task<bool> DeleteTaskCompletelyAsync(int taskId)
    {
        var task = await _taskRepository.GetByIdAsync(taskId);
        if (task == null) return false;

        // Remove every completion record for this task first, so deleting the task itself
        // doesn't leave orphaned TaskCompletion rows pointing at a TaskId that no longer exists.
        var completions = await _taskCompletionRepository.GetCompletionsForTaskAsync(taskId);
        foreach (var completion in completions)
        {
            await _taskCompletionRepository.DeleteAsync(completion);
        }

        await _taskRepository.DeleteByIdAsync(taskId);
        await _notificationService.CancelTaskReminderAsync(taskId);
        return true;
    }

    public async Task<bool> ToggleTaskCompletionAsync(int taskId, DateTime date)
    {
        var task = await _taskRepository.GetByIdAsync(taskId);
        if (task == null) return false;

        var normalizedDate = date.Date;
        var completion = await _taskCompletionRepository.GetCompletionAsync(taskId, normalizedDate);

        if (completion == null)
        {
            // Create new completion
            completion = new TaskCompletion
            {
                TaskId = taskId,
                Date = normalizedDate,
                Completed = true,
                CompletedAt = DateTime.Now,
                XpEarned = task.XpReward
            };
            await _taskCompletionRepository.InsertAsync(completion);

            // Award XP
            await _xpService.AwardXpAsync(task.ChallengeId, task.XpReward);
        }
        else
        {
            // Toggle completion
            completion.Completed = !completion.Completed;
            completion.CompletedAt = completion.Completed ? DateTime.Now : null;
            completion.XpEarned = completion.Completed ? task.XpReward : 0;
            await _taskCompletionRepository.UpdateAsync(completion);

            // Adjust XP
            if (completion.Completed)
            {
                await _xpService.AwardXpAsync(task.ChallengeId, task.XpReward);
            }
            else
            {
                await _xpService.RemoveXpAsync(task.ChallengeId, task.XpReward);
            }
        }

        // Update daily progress
        await UpdateDailyProgressAsync(task.ChallengeId, normalizedDate);

        return true;
    }

    public async Task<bool> MarkTaskCompleteAsync(int taskId, DateTime date)
    {
        var task = await _taskRepository.GetByIdAsync(taskId);
        if (task == null) return false;

        var normalizedDate = date.Date;
        var completion = await _taskCompletionRepository.GetCompletionAsync(taskId, normalizedDate);

        if (completion != null && completion.Completed)
        {
            // Already complete — nothing to do, and importantly we must NOT flip it back
            // off the way ToggleTaskCompletionAsync would.
            return false;
        }

        if (completion == null)
        {
            completion = new TaskCompletion
            {
                TaskId = taskId,
                Date = normalizedDate,
                Completed = true,
                CompletedAt = DateTime.Now,
                XpEarned = task.XpReward
            };
            await _taskCompletionRepository.InsertAsync(completion);
        }
        else
        {
            completion.Completed = true;
            completion.CompletedAt = DateTime.Now;
            completion.XpEarned = task.XpReward;
            await _taskCompletionRepository.UpdateAsync(completion);
        }

        await _xpService.AwardXpAsync(task.ChallengeId, task.XpReward);
        await UpdateDailyProgressAsync(task.ChallengeId, normalizedDate);
        return true;
    }

    public async Task<int> CompletePomodoroRepeatAsync(int taskId, DateTime date)
    {
        var task = await _taskRepository.GetByIdAsync(taskId);
        if (task == null) return 0;

        var normalizedDate = date.Date;
        var completion = await _taskCompletionRepository.GetCompletionAsync(taskId, normalizedDate);

        if (completion == null)
        {
            completion = new TaskCompletion
            {
                TaskId = taskId,
                Date = normalizedDate,
                Completed = false,
                RepeatsCompleted = 0,
                XpEarned = 0
            };
            await _taskCompletionRepository.InsertAsync(completion);
        }

        if (completion.RepeatsCompleted >= task.PomodoroRepeats)
        {
            // Already fully done for today — nothing left to record.
            return completion.RepeatsCompleted;
        }

        completion.RepeatsCompleted++;

        var justCompleted = !completion.Completed && completion.RepeatsCompleted >= task.PomodoroRepeats;
        if (justCompleted)
        {
            completion.Completed = true;
            completion.CompletedAt = DateTime.Now;
            completion.XpEarned = task.XpReward;
        }

        await _taskCompletionRepository.UpdateAsync(completion);

        if (justCompleted)
        {
            await _xpService.AwardXpAsync(task.ChallengeId, task.XpReward);
            await UpdateDailyProgressAsync(task.ChallengeId, normalizedDate);
        }

        return completion.RepeatsCompleted;
    }

    public async Task<double> AddQuantityAsync(int taskId, DateTime date, double amount)
    {
        var task = await _taskRepository.GetByIdAsync(taskId);
        if (task == null) return 0;

        var normalizedDate = date.Date;
        var completion = await _taskCompletionRepository.GetCompletionAsync(taskId, normalizedDate);

        var log = completion != null ? QuantityLog.FromJson(completion.QuantityLogJson) : new QuantityLog();
        log.Amounts.Add(amount);
        var newTotal = log.Total;

        if (completion == null)
        {
            completion = new TaskCompletion
            {
                TaskId = taskId,
                Date = normalizedDate,
                Completed = false,
                QuantityLogged = newTotal,
                QuantityLogJson = log.ToJson(),
                XpEarned = 0
            };
            await _taskCompletionRepository.InsertAsync(completion);
        }
        else
        {
            completion.QuantityLogged = newTotal;
            completion.QuantityLogJson = log.ToJson();
            await _taskCompletionRepository.UpdateAsync(completion);
        }

        var justCompleted = !completion.Completed && IsAtOrAboveTarget(newTotal, task.QuantityTarget);
        if (justCompleted)
        {
            completion.Completed = true;
            completion.CompletedAt = DateTime.Now;
            completion.XpEarned = task.XpReward;
            await _taskCompletionRepository.UpdateAsync(completion);

            await _xpService.AwardXpAsync(task.ChallengeId, task.XpReward);
            await UpdateDailyProgressAsync(task.ChallengeId, normalizedDate);
        }

        return newTotal;
    }

    // A target reached via several partial amounts (e.g. 3.33 + 3.33 + 3.34) can land a hair
    // under the exact target due to floating-point summation — comparing with a small
    // tolerance avoids a fully-logged task being stuck looking incomplete over a rounding
    // error smaller than what's ever shown to the user (values display to 2 decimal places).
    private const double QuantityTargetTolerance = 0.001;

    private static bool IsAtOrAboveTarget(double total, double target) => total >= target - QuantityTargetTolerance;

    public async Task<double> RemoveQuantityLogEntryAsync(int taskId, DateTime date, int amountIndex)
    {
        var task = await _taskRepository.GetByIdAsync(taskId);
        if (task == null) return 0;

        var normalizedDate = date.Date;
        var completion = await _taskCompletionRepository.GetCompletionAsync(taskId, normalizedDate);
        if (completion == null) return 0;

        var log = QuantityLog.FromJson(completion.QuantityLogJson);
        if (amountIndex < 0 || amountIndex >= log.Amounts.Count) return log.Total;

        log.Amounts.RemoveAt(amountIndex);
        var newTotal = log.Total;

        completion.QuantityLogged = newTotal;
        completion.QuantityLogJson = log.ToJson();

        var droppedBelowTarget = completion.Completed && !IsAtOrAboveTarget(newTotal, task.QuantityTarget);
        if (droppedBelowTarget)
        {
            completion.Completed = false;
            completion.CompletedAt = null;
            completion.XpEarned = 0;
        }

        await _taskCompletionRepository.UpdateAsync(completion);

        if (droppedBelowTarget)
        {
            await _xpService.RemoveXpAsync(task.ChallengeId, task.XpReward);
        }

        await UpdateDailyProgressAsync(task.ChallengeId, normalizedDate);
        return newTotal;
    }

    public async Task SyncPhotoTaskCompletionsAsync(int challengeId, DateTime date)
    {
        var normalizedDate = date.Date;

        // Nothing to reconcile if no photo exists yet for this day.
        var photos = await _photoRepository.GetPhotosForDateAsync(challengeId, normalizedDate);
        if (photos.Count == 0) return;

        var photoTasks = (await _taskRepository.GetActiveTasksForChallengeAsync(challengeId))
            .Where(t => t.AutoCompleteOnPhoto);

        foreach (var task in photoTasks)
        {
            await MarkTaskCompleteAsync(task.Id, normalizedDate);
        }
    }

    public async Task<List<TaskCompletion>> GetTodayCompletionsAsync(int challengeId)
    {
        return await GetCompletionsForDateAsync(challengeId, DateTime.Today);
    }

    public async Task<List<TaskCompletion>> GetCompletionsForDateAsync(int challengeId, DateTime date)
    {
        return await _taskCompletionRepository.GetCompletionsForDateAsync(date, challengeId);
    }

    public async Task<bool> IsTaskCompletedAsync(int taskId, DateTime date)
    {
        var completion = await _taskCompletionRepository.GetCompletionAsync(taskId, date.Date);
        return completion?.Completed ?? false;
    }

    private async Task UpdateDailyProgressAsync(int challengeId, DateTime date)
    {
        var tasks = await _taskRepository.GetActiveTasksForChallengeAsync(challengeId);
        var completions = await _taskCompletionRepository.GetCompletionsForDateAsync(date, challengeId);

        var completedCount = completions.Count(c => c.Completed);
        var totalXp = completions.Where(c => c.Completed).Sum(c => c.XpEarned);

        var requiredTaskIds = tasks.Where(t => t.IsRequired).Select(t => t.Id).ToHashSet();
        var requiredCompletedCount = completions.Count(c => c.Completed && requiredTaskIds.Contains(c.TaskId));

        var progress = await _dailyProgressRepository.GetProgressForDateAsync(challengeId, date);
        if (progress == null)
        {
            progress = new DailyProgress
            {
                ChallengeId = challengeId,
                Date = date.Date,
                TasksCompleted = completedCount,
                TasksTotal = tasks.Count,
                RequiredTasksCompleted = requiredCompletedCount,
                RequiredTasksTotal = requiredTaskIds.Count,
                XpEarned = totalXp,
                PhotoCount = 0,
                UpdatedAt = DateTime.Now
            };
            await _dailyProgressRepository.InsertAsync(progress);
        }
        else
        {
            progress.RequiredTasksCompleted = requiredCompletedCount;
            progress.RequiredTasksTotal = requiredTaskIds.Count;
            progress.TasksCompleted = completedCount;
            progress.TasksTotal = tasks.Count;
            progress.XpEarned = totalXp;
            progress.UpdatedAt = DateTime.Now;
            await _dailyProgressRepository.UpdateAsync(progress);
        }

        // Update streak
        await _xpService.UpdateStreakAsync(challengeId, date);
    }
}
