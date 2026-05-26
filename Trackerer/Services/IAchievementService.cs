using Trackerer.Models;

namespace Trackerer.Services;

public interface IAchievementService
{
    Task InitializeAchievementsAsync(int challengeId);
    Task<List<Achievement>> GetAchievementsAsync(int challengeId);
    Task<List<Achievement>> GetUnlockedAchievementsAsync(int challengeId);
    Task CheckLevelAchievementsAsync(int challengeId, int level);
    Task CheckXpAchievementsAsync(int challengeId, int totalXp);
    Task CheckStreakAchievementsAsync(int challengeId, int streak);
    Task CheckPhotoAchievementsAsync(int challengeId, int photoCount);
    Task CheckTaskAchievementsAsync(int challengeId, int taskCount);
    Task UnlockAchievementAsync(int challengeId, AchievementType type);
}
