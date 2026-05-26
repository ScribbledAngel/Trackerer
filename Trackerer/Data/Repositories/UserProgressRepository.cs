using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public class UserProgressRepository : Repository<UserProgress>, IUserProgressRepository
{
    public UserProgressRepository(TrackererDbContext context) : base(context)
    {
    }

    public async Task<UserProgress?> GetProgressForChallengeAsync(int challengeId)
    {
        return await GetFirstOrDefaultAsync(up => up.ChallengeId == challengeId);
    }
}
