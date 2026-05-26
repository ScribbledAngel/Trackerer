using Trackerer.Data.Repositories;
using Trackerer.Models;

namespace Trackerer.Services;

public class TaskService : ITaskService
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITaskCompletionRepository _taskCompletionRepository;
    private readonly IDailyProgressRepository _dailyProgressRepository;
    private readonly IXpService _xpService;

    public TaskService(
        ITaskRepository taskRepository,
        ITaskCompletionRepository taskCompletionRepository,
        IDailyProgressRepository dailyProgressRepository,
        IXpService xpService)
    {
        _taskRepository = taskRepository;
        _taskCompletionRepository = taskCompletionRepository;
        _dailyProgressRepository = dailyProgressRepository;
        _xpService = xpService;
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
        return await _taskRepository.InsertAsync(task);
    }

    public async Task<int> UpdateTaskAsync(ChallengeTask task)
    {
        return await _taskRepository.UpdateAsync(task);
    }

    public async Task<int> DeleteTaskAsync(int taskId)
    {
        return await _taskRepository.DeleteByIdAsync(taskId);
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

        var progress = await _dailyProgressRepository.GetProgressForDateAsync(challengeId, date);
        if (progress == null)
        {
            progress = new DailyProgress
            {
                ChallengeId = challengeId,
                Date = date.Date,
                TasksCompleted = completedCount,
                TasksTotal = tasks.Count,
                XpEarned = totalXp,
                PhotoCount = 0,
                UpdatedAt = DateTime.Now
            };
            await _dailyProgressRepository.InsertAsync(progress);
        }
        else
        {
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
