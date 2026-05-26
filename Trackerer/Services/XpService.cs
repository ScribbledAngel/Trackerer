using Trackerer.Data.Repositories;
using Trackerer.Models;

namespace Trackerer.Services;

public class XpService : IXpService
{
    private readonly IUserProgressRepository _userProgressRepository;
    private readonly IDailyProgressRepository _dailyProgressRepository;
    private readonly IAchievementService _achievementService;
    private const int XP_PER_LEVEL = 100;

    public XpService(
        IUserProgressRepository userProgressRepository,
        IDailyProgressRepository dailyProgressRepository,
        IAchievementService achievementService)
    {
        _userProgressRepository = userProgressRepository;
        _dailyProgressRepository = dailyProgressRepository;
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
        var progress = await GetOrCreateProgressAsync(challengeId);
        var normalizedDate = date.Date;

        // Get daily progress for the date
        var dailyProgress = await _dailyProgressRepository.GetProgressForDateAsync(challengeId, normalizedDate);
        if (dailyProgress == null || !dailyProgress.IsComplete)
        {
            return;
        }

        // Check if this continues a streak
        var lastCompletionDate = progress.LastCompletionDate.Date;
        var yesterday = normalizedDate.AddDays(-1);

        if (lastCompletionDate == DateTime.MinValue.Date || lastCompletionDate == yesterday)
        {
            // Continue or start streak
            progress.CurrentStreak++;
        }
        else if (lastCompletionDate < yesterday)
        {
            // Streak broken, reset
            progress.CurrentStreak = 1;
        }
        // If lastCompletionDate == normalizedDate, we're updating the same day, don't change streak

        // Update longest streak
        if (progress.CurrentStreak > progress.LongestStreak)
        {
            progress.LongestStreak = progress.CurrentStreak;
        }

        progress.LastCompletionDate = normalizedDate;
        progress.UpdatedAt = DateTime.Now;

        await _userProgressRepository.UpdateAsync(progress);

        // Check for streak achievements
        await _achievementService.CheckStreakAchievementsAsync(challengeId, progress.CurrentStreak);
    }

    public async Task<int> GetCurrentStreakAsync(int challengeId)
    {
        var progress = await GetOrCreateProgressAsync(challengeId);

        // Check if streak is still valid (completed yesterday or today)
        var lastDate = progress.LastCompletionDate.Date;
        var today = DateTime.Today;
        var yesterday = today.AddDays(-1);

        if (lastDate != today && lastDate != yesterday && lastDate != DateTime.MinValue.Date)
        {
            // Streak broken
            progress.CurrentStreak = 0;
            await _userProgressRepository.UpdateAsync(progress);
        }

        return progress.CurrentStreak;
    }

    public async Task<int> GetLongestStreakAsync(int challengeId)
    {
        var progress = await GetOrCreateProgressAsync(challengeId);
        return progress.LongestStreak;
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
