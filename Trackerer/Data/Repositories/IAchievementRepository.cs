using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public interface IAchievementRepository : IRepository<Achievement>
{
    Task<List<Achievement>> GetAchievementsForChallengeAsync(int challengeId);
    Task<List<Achievement>> GetUnlockedAchievementsAsync(int challengeId);
    Task<Achievement?> GetAchievementByTypeAsync(int challengeId, AchievementType type);
}
