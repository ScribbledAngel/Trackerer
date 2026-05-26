namespace Trackerer.Services;

public interface IXpService
{
    Task AwardXpAsync(int challengeId, int xpAmount);
    Task RemoveXpAsync(int challengeId, int xpAmount);
    Task<int> GetCurrentXpAsync(int challengeId);
    Task<int> GetCurrentLevelAsync(int challengeId);
    Task<double> GetLevelProgressAsync(int challengeId);
    Task UpdateStreakAsync(int challengeId, DateTime date);
    Task<int> GetCurrentStreakAsync(int challengeId);
    Task<int> GetLongestStreakAsync(int challengeId);
    int CalculateLevelFromXp(int xp);
    int CalculateXpForLevel(int level);
}
