using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public class AchievementRepository : Repository<Achievement>, IAchievementRepository
{
    public AchievementRepository(TrackererDbContext context) : base(context)
    {
    }

    public async Task<List<Achievement>> GetAchievementsForChallengeAsync(int challengeId)
    {
        return await GetAsync(a => a.ChallengeId == challengeId);
    }

    public async Task<List<Achievement>> GetUnlockedAchievementsAsync(int challengeId)
    {
        var achievements = await GetAsync(a => a.ChallengeId == challengeId && a.IsUnlocked);
        return achievements.OrderByDescending(a => a.UnlockedDate).ToList();
    }

    public async Task<Achievement?> GetAchievementByTypeAsync(int challengeId, AchievementType type)
    {
        return await GetFirstOrDefaultAsync(a => a.ChallengeId == challengeId && a.Type == type);
    }
}
