using Trackerer.Models;

namespace Trackerer.Services;

public interface IChallengeService
{
    Task<Challenge?> GetActiveChallengeAsync();
    Task<Challenge?> GetChallengeByIdAsync(int id);
    Task<List<Challenge>> GetAllChallengesAsync();
    Task<int> CreateChallengeAsync(string name, int durationDays);
    Task<int> UpdateChallengeAsync(Challenge challenge);
    Task<bool> EndChallengeAsync(int challengeId);
    Task InitializeUserProgressAsync(int challengeId);

    /// <summary>
    /// Checks every elapsed day since the last check for a missed required task and, if one
    /// is found, restarts the challenge at Day 1 (strict 75Hard rule). Safe to call repeatedly —
    /// each past day is only ever evaluated once. Returns true if a restart just happened.
    /// </summary>
    Task<bool> CheckAndApplyDailyResetAsync(int challengeId);
}
