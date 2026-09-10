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
    /// Checks every elapsed day since the last check for a missed required task and, for each
    /// one found, extends the challenge by a day (shifts StartDate/EndDate forward) so the
    /// missed day gets another chance instead of restarting the whole challenge at Day 1.
    /// Safe to call repeatedly — each past day is only ever evaluated once. Returns true if
    /// at least one extension just happened.
    /// </summary>
    Task<bool> CheckAndApplyDailyResetAsync(int challengeId);
}
