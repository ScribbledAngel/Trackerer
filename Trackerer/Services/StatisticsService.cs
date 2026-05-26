using Trackerer.Data.Repositories;
using Trackerer.Models;

namespace Trackerer.Services;

public class StatisticsService : IStatisticsService
{
    private readonly IDailyProgressRepository _dailyProgressRepository;
    private readonly IUserProgressRepository _userProgressRepository;
    private readonly ITaskCompletionRepository _taskCompletionRepository;
    private readonly IPhotoRepository _photoRepository;
    private readonly ITaskRepository _taskRepository;

    public StatisticsService(
        IDailyProgressRepository dailyProgressRepository,
        IUserProgressRepository userProgressRepository,
        ITaskCompletionRepository taskCompletionRepository,
        IPhotoRepository photoRepository,
        ITaskRepository taskRepository)
    {
        _dailyProgressRepository = dailyProgressRepository;
        _userProgressRepository = userProgressRepository;
        _taskCompletionRepository = taskCompletionRepository;
        _photoRepository = photoRepository;
        _taskRepository = taskRepository;
    }

    public async Task<StatisticsSummary> GetStatisticsSummaryAsync(int challengeId)
    {
        var allProgress = await _dailyProgressRepository.GetProgressForChallengeAsync(challengeId);
        var userProgress = await _userProgressRepository.GetProgressForChallengeAsync(challengeId);

        var totalDays = allProgress.Count;
        var perfectDays = allProgress.Count(p => p.IsComplete);
        var completionPercentage = totalDays > 0 ? (double)perfectDays / totalDays * 100 : 0;

        var totalXp = allProgress.Sum(p => p.XpEarned);
        var totalTasksCompleted = await GetTotalTasksCompletedAsync(challengeId);
        var totalPhotos = await GetTotalPhotosAddedAsync(challengeId);

        return new StatisticsSummary
        {
            CompletionPercentage = completionPercentage,
            TotalXpEarned = totalXp,
            TasksCompleted = totalTasksCompleted,
            PhotosAdded = totalPhotos,
            CurrentStreak = userProgress?.CurrentStreak ?? 0,
            LongestStreak = userProgress?.LongestStreak ?? 0,
            CurrentLevel = userProgress?.CurrentLevel ?? 1,
            DaysActive = totalDays,
            PerfectDays = perfectDays
        };
    }

    public async Task<List<ChartDataPoint>> GetWeeklyCompletionDataAsync(int challengeId)
    {
        var endDate = DateTime.Today;
        var startDate = endDate.AddDays(-27); // Last 4 weeks
        var progress = await _dailyProgressRepository.GetProgressForDateRangeAsync(challengeId, startDate, endDate);

        var weeklyData = progress
            .GroupBy(p => GetWeekStartDate(p.Date))
            .OrderBy(g => g.Key)
            .Select(g => new ChartDataPoint
            {
                Label = $"Week {g.Key:MMM dd}",
                Value = g.Average(p => p.CompletionPercentage),
                Date = g.Key
            })
            .ToList();

        return weeklyData;
    }

    public async Task<List<ChartDataPoint>> GetMonthlyCompletionDataAsync(int challengeId)
    {
        var endDate = DateTime.Today;
        var startDate = endDate.AddMonths(-6); // Last 6 months
        var progress = await _dailyProgressRepository.GetProgressForDateRangeAsync(challengeId, startDate, endDate);

        var monthlyData = progress
            .GroupBy(p => new DateTime(p.Date.Year, p.Date.Month, 1))
            .OrderBy(g => g.Key)
            .Select(g => new ChartDataPoint
            {
                Label = g.Key.ToString("MMM yyyy"),
                Value = g.Average(p => p.CompletionPercentage),
                Date = g.Key
            })
            .ToList();

        return monthlyData;
    }

    public async Task<List<ChartDataPoint>> GetWeeklyXpDataAsync(int challengeId)
    {
        var endDate = DateTime.Today;
        var startDate = endDate.AddDays(-27); // Last 4 weeks
        var progress = await _dailyProgressRepository.GetProgressForDateRangeAsync(challengeId, startDate, endDate);

        var weeklyData = progress
            .GroupBy(p => GetWeekStartDate(p.Date))
            .OrderBy(g => g.Key)
            .Select(g => new ChartDataPoint
            {
                Label = $"Week {g.Key:MMM dd}",
                Value = g.Sum(p => p.XpEarned),
                Date = g.Key
            })
            .ToList();

        return weeklyData;
    }

    public async Task<List<ChartDataPoint>> GetMonthlyXpDataAsync(int challengeId)
    {
        var endDate = DateTime.Today;
        var startDate = endDate.AddMonths(-6); // Last 6 months
        var progress = await _dailyProgressRepository.GetProgressForDateRangeAsync(challengeId, startDate, endDate);

        var monthlyData = progress
            .GroupBy(p => new DateTime(p.Date.Year, p.Date.Month, 1))
            .OrderBy(g => g.Key)
            .Select(g => new ChartDataPoint
            {
                Label = g.Key.ToString("MMM yyyy"),
                Value = g.Sum(p => p.XpEarned),
                Date = g.Key
            })
            .ToList();

        return monthlyData;
    }

    public async Task<int> GetTotalTasksCompletedAsync(int challengeId)
    {
        // Get all tasks for the challenge
        var tasks = await _taskRepository.GetTasksForChallengeAsync(challengeId);
        var taskIds = tasks.Select(t => t.Id).ToHashSet();

        // Count completed task completions for those tasks
        return await _taskCompletionRepository.CountAsync(tc => taskIds.Contains(tc.TaskId) && tc.Completed);
    }

    public async Task<int> GetTotalPhotosAddedAsync(int challengeId)
    {
        var photos = await _photoRepository.GetPhotosForChallengeAsync(challengeId);
        return photos.Count;
    }

    private DateTime GetWeekStartDate(DateTime date)
    {
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return date.AddDays(-1 * diff).Date;
    }
}
