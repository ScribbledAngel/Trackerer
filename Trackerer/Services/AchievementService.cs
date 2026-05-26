using Trackerer.Data.Repositories;
using Trackerer.Models;

namespace Trackerer.Services;

public class AchievementService : IAchievementService
{
    private readonly IAchievementRepository _achievementRepository;

    public AchievementService(IAchievementRepository achievementRepository)
    {
        _achievementRepository = achievementRepository;
    }

    public async Task InitializeAchievementsAsync(int challengeId)
    {
        var achievementDefinitions = new List<(AchievementType Type, string Name, string Description, string Icon)>
        {
            (AchievementType.FirstDay, "First Step", "Complete your first day", "🎯"),
            (AchievementType.FirstWeek, "Week Warrior", "Complete 7 days", "📅"),
            (AchievementType.FirstMonth, "Month Master", "Complete 30 days", "🗓️"),
            (AchievementType.Streak7, "Week Streak", "Maintain a 7-day streak", "🔥"),
            (AchievementType.Streak30, "Month Streak", "Maintain a 30-day streak", "🔥🔥"),
            (AchievementType.Streak100, "Century Streak", "Maintain a 100-day streak", "🔥🔥🔥"),
            (AchievementType.Level5, "Rising Star", "Reach level 5", "⭐"),
            (AchievementType.Level10, "Expert", "Reach level 10", "⭐⭐"),
            (AchievementType.Level25, "Master", "Reach level 25", "⭐⭐⭐"),
            (AchievementType.Level50, "Legend", "Reach level 50", "👑"),
            (AchievementType.Xp1000, "XP Collector", "Earn 1,000 XP", "💎"),
            (AchievementType.Xp5000, "XP Hunter", "Earn 5,000 XP", "💎💎"),
            (AchievementType.Xp10000, "XP Master", "Earn 10,000 XP", "💎💎💎"),
            (AchievementType.Photo100, "Photographer", "Add 100 photos", "📸"),
            (AchievementType.Photo500, "Photo Master", "Add 500 photos", "📷"),
            (AchievementType.Task100, "Task Crusher", "Complete 100 tasks", "✅"),
            (AchievementType.Task500, "Task Master", "Complete 500 tasks", "✅✅"),
            (AchievementType.PerfectWeek, "Perfect Week", "Complete all tasks for 7 consecutive days", "🏆"),
            (AchievementType.PerfectMonth, "Perfect Month", "Complete all tasks for 30 consecutive days", "🏆🏆")
        };

        foreach (var def in achievementDefinitions)
        {
            var achievement = new Achievement
            {
                ChallengeId = challengeId,
                Type = def.Type,
                Name = def.Name,
                Description = def.Description,
                Icon = def.Icon,
                IsUnlocked = false,
                UnlockedDate = null
            };
            await _achievementRepository.InsertAsync(achievement);
        }
    }

    public async Task<List<Achievement>> GetAchievementsAsync(int challengeId)
    {
        return await _achievementRepository.GetAchievementsForChallengeAsync(challengeId);
    }

    public async Task<List<Achievement>> GetUnlockedAchievementsAsync(int challengeId)
    {
        return await _achievementRepository.GetUnlockedAchievementsAsync(challengeId);
    }

    public async Task CheckLevelAchievementsAsync(int challengeId, int level)
    {
        if (level >= 5)
            await UnlockAchievementAsync(challengeId, AchievementType.Level5);
        if (level >= 10)
            await UnlockAchievementAsync(challengeId, AchievementType.Level10);
        if (level >= 25)
            await UnlockAchievementAsync(challengeId, AchievementType.Level25);
        if (level >= 50)
            await UnlockAchievementAsync(challengeId, AchievementType.Level50);
    }

    public async Task CheckXpAchievementsAsync(int challengeId, int totalXp)
    {
        if (totalXp >= 1000)
            await UnlockAchievementAsync(challengeId, AchievementType.Xp1000);
        if (totalXp >= 5000)
            await UnlockAchievementAsync(challengeId, AchievementType.Xp5000);
        if (totalXp >= 10000)
            await UnlockAchievementAsync(challengeId, AchievementType.Xp10000);
    }

    public async Task CheckStreakAchievementsAsync(int challengeId, int streak)
    {
        if (streak >= 1)
            await UnlockAchievementAsync(challengeId, AchievementType.FirstDay);
        if (streak >= 7)
        {
            await UnlockAchievementAsync(challengeId, AchievementType.FirstWeek);
            await UnlockAchievementAsync(challengeId, AchievementType.Streak7);
        }
        if (streak >= 30)
        {
            await UnlockAchievementAsync(challengeId, AchievementType.FirstMonth);
            await UnlockAchievementAsync(challengeId, AchievementType.Streak30);
        }
        if (streak >= 100)
            await UnlockAchievementAsync(challengeId, AchievementType.Streak100);
    }

    public async Task CheckPhotoAchievementsAsync(int challengeId, int photoCount)
    {
        if (photoCount >= 100)
            await UnlockAchievementAsync(challengeId, AchievementType.Photo100);
        if (photoCount >= 500)
            await UnlockAchievementAsync(challengeId, AchievementType.Photo500);
    }

    public async Task CheckTaskAchievementsAsync(int challengeId, int taskCount)
    {
        if (taskCount >= 100)
            await UnlockAchievementAsync(challengeId, AchievementType.Task100);
        if (taskCount >= 500)
            await UnlockAchievementAsync(challengeId, AchievementType.Task500);
    }

    public async Task UnlockAchievementAsync(int challengeId, AchievementType type)
    {
        var achievement = await _achievementRepository.GetAchievementByTypeAsync(challengeId, type);
        if (achievement != null && !achievement.IsUnlocked)
        {
            achievement.IsUnlocked = true;
            achievement.UnlockedDate = DateTime.Now;
            await _achievementRepository.UpdateAsync(achievement);
        }
    }
}
