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
}
