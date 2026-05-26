using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public class ChallengeRepository : Repository<Challenge>, IChallengeRepository
{
    public ChallengeRepository(TrackererDbContext context) : base(context)
    {
    }

    public async Task<Challenge?> GetActiveChallengeAsync()
    {
        return await GetFirstOrDefaultAsync(c => c.IsActive);
    }

    public async Task<List<Challenge>> GetCompletedChallengesAsync()
    {
        return await GetAsync(c => !c.IsActive && c.EndDate < DateTime.Today);
    }
}
