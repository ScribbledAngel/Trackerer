using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public interface IDailyProgressRepository : IRepository<DailyProgress>
{
    Task<DailyProgress?> GetProgressForDateAsync(int challengeId, DateTime date);
    Task<List<DailyProgress>> GetProgressForDateRangeAsync(int challengeId, DateTime startDate, DateTime endDate);
    Task<List<DailyProgress>> GetProgressForChallengeAsync(int challengeId);
}
