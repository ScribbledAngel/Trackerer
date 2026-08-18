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
        // dp.Date is always stored pre-normalized to midnight, so compare it directly — a
        // `.Date` member access here isn't SQL-translatable by sqlite-net-pcl and crashes
        // (NotSupportedException: "Member access failed to compile expression").
        return await GetFirstOrDefaultAsync(dp => dp.ChallengeId == challengeId && dp.Date == normalizedDate);
    }

    public async Task<List<DailyProgress>> GetProgressForDateRangeAsync(int challengeId, DateTime startDate, DateTime endDate)
    {
        var normalizedStart = startDate.Date;
        var normalizedEnd = endDate.Date;
        var progress = await GetAsync(dp => dp.ChallengeId == challengeId
            && dp.Date >= normalizedStart
            && dp.Date <= normalizedEnd);
        return progress.OrderBy(dp => dp.Date).ToList();
    }

    public async Task<List<DailyProgress>> GetProgressForChallengeAsync(int challengeId)
    {
        var progress = await GetAsync(dp => dp.ChallengeId == challengeId);
        return progress.OrderBy(dp => dp.Date).ToList();
    }
}
