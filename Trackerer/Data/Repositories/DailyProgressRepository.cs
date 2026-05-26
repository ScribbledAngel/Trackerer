using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public class DailyProgressRepository : Repository<DailyProgress>, IDailyProgressRepository
{
    public DailyProgressRepository(TrackererDbContext context) : base(context)
    {
    }

    public async Task<DailyProgress?> GetProgressForDateAsync(int challengeId, DateTime date)
    {
        var normalizedDate = date.Date;
        return await GetFirstOrDefaultAsync(dp => dp.ChallengeId == challengeId && dp.Date.Date == normalizedDate);
    }

    public async Task<List<DailyProgress>> GetProgressForDateRangeAsync(int challengeId, DateTime startDate, DateTime endDate)
    {
        var normalizedStart = startDate.Date;
        var normalizedEnd = endDate.Date;
        var progress = await GetAsync(dp => dp.ChallengeId == challengeId 
            && dp.Date.Date >= normalizedStart 
            && dp.Date.Date <= normalizedEnd);
        return progress.OrderBy(dp => dp.Date).ToList();
    }

    public async Task<List<DailyProgress>> GetProgressForChallengeAsync(int challengeId)
    {
        var progress = await GetAsync(dp => dp.ChallengeId == challengeId);
        return progress.OrderBy(dp => dp.Date).ToList();
    }
}
