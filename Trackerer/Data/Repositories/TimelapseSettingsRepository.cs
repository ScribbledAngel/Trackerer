using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public class TimelapseSettingsRepository : Repository<TimelapseSettings>, ITimelapseSettingsRepository
{
    public TimelapseSettingsRepository(TrackererDbContext context) : base(context)
    {
    }

    public async Task<TimelapseSettings?> GetByChallengeIdAsync(int challengeId)
    {
        return await GetFirstOrDefaultAsync(s => s.ChallengeId == challengeId);
    }

    public async Task UpsertAsync(TimelapseSettings settings)
    {
        var existing = await GetByChallengeIdAsync(settings.ChallengeId);
        if (existing == null)
        {
            await InsertAsync(settings);
        }
        else
        {
            settings.Id = existing.Id;
            await UpdateAsync(settings);
        }
    }
}
