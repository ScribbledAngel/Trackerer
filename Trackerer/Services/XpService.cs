using Trackerer.Data.Repositories;
using Trackerer.Models;

namespace Trackerer.Services;

public class XpService : IXpService
{
    private readonly IUserProgressRepository _userProgressRepository;
    private readonly IDailyProgressRepository _dailyProgressRepository;
    private readonly ITaskRepository _taskRepository;
    private readonly ITaskCompletionRepository _taskCompletionRepository;
    private readonly IAchievementService _achievementService;
    private const int XP_PER_LEVEL = 100;

    public XpService(
        IUserProgressRepository userProgressRepository,
        IDailyProgressRepository dailyProgressRepository,
        ITaskRepository taskRepository,
        ITaskCompletionRepository taskCompletionRepository,
        IAchievementService achievementService)
    {
        _userProgressRepository = userProgressRepository;
        _dailyProgressRepository = dailyProgressRepository;
        _taskRepository = taskRepository;
        _taskCompletionRepository = taskCompletionRepository;
        _achievementService = achievementService;
    }

    public async Task AwardXpAsync(int challengeId, int xpAmount)
    {
        var progress = await GetOrCreateProgressAsync(challengeId);
        var oldLevel = progress.CurrentLevel;

        progress.CurrentXp += xpAmount;
        progress.CurrentLevel = CalculateLevelFromXp(progress.CurrentXp);
        progress.UpdatedAt = DateTime.Now;

        await _userProgressRepository.UpdateAsync(progress);

        // Check for level achievements
        if (progress.CurrentLevel > oldLevel)
        {
            await _achievementService.CheckLevelAchievementsAsync(challengeId, progress.CurrentLevel);
        }

        // Check for XP achievements
        await _achievementService.CheckXpAchievementsAsync(challengeId, progress.CurrentXp);
    }

    public async Task RemoveXpAsync(int challengeId, int xpAmount)
    {
        var progress = await GetOrCreateProgressAsync(challengeId);

        progress.CurrentXp = Math.Max(0, progress.CurrentXp - xpAmount);
        progress.CurrentLevel = CalculateLevelFromXp(progress.CurrentXp);
        progress.UpdatedAt = DateTime.Now;

        await _userProgressRepository.UpdateAsync(progress);
    }

    public async Task<int> GetCurrentXpAsync(int challengeId)
    {
        var progress = await GetOrCreateProgressAsync(challengeId);
        return progress.CurrentXp;
    }

    public async Task<int> GetCurrentLevelAsync(int challengeId)
    {
        var progress = await GetOrCreateProgressAsync(challengeId);
        return progress.CurrentLevel;
    }

    public async Task<double> GetLevelProgressAsync(int challengeId)
    {
        var progress = await GetOrCreateProgressAsync(challengeId);
        return progress.LevelProgress;
    }

    public async Task UpdateStreakAsync(int challengeId, DateTime date)
    {
        // `date` is kept for interface/back-compat but the streak is always fully
        // recomputed from DailyProgress history (see RecalculateStreakAsync) rather than
        // incrementally patched — that's what makes it resilient to a day being
        // un-completed again or an earlier day being edited after a later one.
        var progress = await GetOrCreateProgressAsync(challengeId);
        await RecalculateStreakAsync(challengeId, progress);

        // Check for streak achievements
        await _achievementService.CheckStreakAchievementsAsync(challengeId, progress.CurrentStreak);
    }

    public async Task<int> GetCurrentStreakAsync(int challengeId)
    {
        var progress = await GetOrCreateProgressAsync(challengeId);
        await RecalculateStreakAsync(challengeId, progress);
        return progress.CurrentStreak;
    }

    public async Task<int> GetLongestStreakAsync(int challengeId)
    {
        var progress = await GetOrCreateProgressAsync(challengeId);
        await RecalculateStreakAsync(challengeId, progress);
        return progress.LongestStreak;
    }

    /// <summary>
    /// Recomputes CurrentStreak/LongestStreak/LastCompletionDate from the full DailyProgress
    /// history for the challenge, instead of patching them incrementally. This is what makes
    /// the streak self-correct when:
    ///  - a previously-complete day gets un-completed (unchecking a task, removing a
    ///    quantity log entry) — the old incremental logic never rolled the streak back;
    ///  - the user edits an earlier day after a later one was already recorded — the old
    ///    logic could move LastCompletionDate backwards and corrupt future comparisons.
    ///
    /// A day counts toward the streak only if every REQUIRED task was completed — an optional
    /// task left undone doesn't break it (matching the "must complete for streak" label on
    /// ChallengeTask.IsRequired, and the same required-only rule ChallengeService uses to
    /// decide whether a day needs to extend the challenge). This is computed fresh from
    /// TaskCompletion/ChallengeTask here rather than trusting DailyProgress's own
    /// RequiredTasksCompleted/Total columns, so it's correct even for days recorded before
    /// those columns existed.
    /// </summary>
    private async Task RecalculateStreakAsync(int challengeId, UserProgress progress)
    {
        var history = await _dailyProgressRepository.GetProgressForChallengeAsync(challengeId);
        var requiredTaskIds = (await _taskRepository.GetActiveTasksForChallengeAsync(challengeId))
            .Where(t => t.IsRequired)
            .Select(t => t.Id)
            .ToHashSet();

        var completedDates = new List<DateTime>();
        if (requiredTaskIds.Count > 0)
        {
            foreach (var dp in history.OrderBy(dp => dp.Date))
            {
                var date = dp.Date.Date;
                var completions = await _taskCompletionRepository.GetCompletionsForDateAsync(date, challengeId);
                var allRequiredDone = requiredTaskIds.All(id => completions.Any(c => c.TaskId == id && c.Completed));
                if (allRequiredDone)
                {
                    completedDates.Add(date);
                }
            }
        }
        completedDates = completedDates.Distinct().OrderBy(d => d).ToList();

        var longestStreak = 0;
        var runLength = 0;
        DateTime? previousDate = null;

        foreach (var completedDate in completedDates)
        {
            runLength = previousDate.HasValue && completedDate == previousDate.Value.AddDays(1)
                ? runLength + 1
                : 1;

            if (runLength > longestStreak)
            {
                longestStreak = runLength;
            }

            previousDate = completedDate;
        }

        var currentStreak = 0;
        if (completedDates.Count > 0)
        {
            var today = DateTime.Today;
            var lastCompleted = completedDates[^1];

            // The streak is still "alive" if the most recent completed day is today or
            // yesterday; otherwise a day was missed and the current streak is 0.
            if (lastCompleted == today || lastCompleted == today.AddDays(-1))
            {
                currentStreak = 1;
                for (var i = completedDates.Count - 2; i >= 0; i--)
                {
                    if (completedDates[i] == completedDates[i + 1].AddDays(-1))
                    {
                        currentStreak++;
                    }
                    else
                    {
                        break;
                    }
                }
            }
        }

        progress.CurrentStreak = currentStreak;
        progress.LongestStreak = longestStreak;
        progress.LastCompletionDate = completedDates.Count > 0 ? completedDates[^1] : DateTime.MinValue;
        progress.UpdatedAt = DateTime.Now;

        await _userProgressRepository.UpdateAsync(progress);
    }

    public int CalculateLevelFromXp(int xp)
    {
        return (xp / XP_PER_LEVEL) + 1;
    }

    public int CalculateXpForLevel(int level)
    {
        return (level - 1) * XP_PER_LEVEL;
    }

    private async Task<UserProgress> GetOrCreateProgressAsync(int challengeId)
    {
        var progress = await _userProgressRepository.GetProgressForChallengeAsync(challengeId);
        if (progress == null)
        {
            progress = new UserProgress
            {
                ChallengeId = challengeId,
                CurrentXp = 0,
                CurrentLevel = 1,
                CurrentStreak = 0,
                LongestStreak = 0,
                LastCompletionDate = DateTime.MinValue,
                UpdatedAt = DateTime.Now
            };
            await _userProgressRepository.InsertAsync(progress);
        }
        return progress;
    }
}
