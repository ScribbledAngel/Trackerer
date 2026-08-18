using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public class PhotoRepository : Repository<Photo>, IPhotoRepository
{
    public PhotoRepository(TrackererDbContext context) : base(context)
    {
    }

    public async Task<List<Photo>> GetPhotosForDateAsync(int challengeId, DateTime date)
    {
        var normalizedDate = date.Date;
        // p.Date is always stored pre-normalized to midnight, so compare it directly — a
        // `.Date` member access here isn't SQL-translatable by sqlite-net-pcl and crashes
        // (NotSupportedException: "Member access failed to compile expression").
        var photos = await GetAsync(p => p.ChallengeId == challengeId && p.Date == normalizedDate);
        return photos.OrderByDescending(p => p.Timestamp).ToList();
    }

    public async Task<List<Photo>> GetPhotosForChallengeAsync(int challengeId)
    {
        var photos = await GetAsync(p => p.ChallengeId == challengeId);
        return photos.OrderByDescending(p => p.Timestamp).ToList();
    }

    public async Task<List<Photo>> GetPhotosForDateRangeAsync(int challengeId, DateTime startDate, DateTime endDate)
    {
        var normalizedStart = startDate.Date;
        var normalizedEnd = endDate.Date;
        var photos = await GetAsync(p => p.ChallengeId == challengeId
            && p.Date >= normalizedStart
            && p.Date <= normalizedEnd);
        return photos.OrderByDescending(p => p.Timestamp).ToList();
    }
}
