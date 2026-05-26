using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public interface IChallengeRepository : IRepository<Challenge>
{
    Task<Challenge?> GetActiveChallengeAsync();
    Task<List<Challenge>> GetCompletedChallengesAsync();
}
