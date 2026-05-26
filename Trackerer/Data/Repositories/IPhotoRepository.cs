using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public interface IPhotoRepository : IRepository<Photo>
{
    Task<List<Photo>> GetPhotosForDateAsync(int challengeId, DateTime date);
    Task<List<Photo>> GetPhotosForChallengeAsync(int challengeId);
    Task<List<Photo>> GetPhotosForDateRangeAsync(int challengeId, DateTime startDate, DateTime endDate);
}
