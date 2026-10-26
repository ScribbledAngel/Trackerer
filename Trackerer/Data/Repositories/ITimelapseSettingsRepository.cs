using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public interface ITimelapseSettingsRepository : IRepository<TimelapseSettings>
{
    Task<TimelapseSettings?> GetByChallengeIdAsync(int challengeId);

    /// <summary>Inserts or updates the settings row for a given challenge (keyed on ChallengeId).</summary>
    Task UpsertAsync(TimelapseSettings settings);
}
