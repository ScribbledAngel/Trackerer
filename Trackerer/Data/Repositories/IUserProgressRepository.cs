using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public interface IUserProgressRepository : IRepository<UserProgress>
{
    Task<UserProgress?> GetProgressForChallengeAsync(int challengeId);
}
