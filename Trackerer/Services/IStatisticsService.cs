using Trackerer.Models;

namespace Trackerer.Services;

public interface IStatisticsService
{
    Task<StatisticsSummary> GetStatisticsSummaryAsync(int challengeId);
    Task<List<ChartDataPoint>> GetWeeklyCompletionDataAsync(int challengeId);
    Task<List<ChartDataPoint>> GetMonthlyCompletionDataAsync(int challengeId);
    Task<List<ChartDataPoint>> GetWeeklyXpDataAsync(int challengeId);
    Task<List<ChartDataPoint>> GetMonthlyXpDataAsync(int challengeId);
    Task<int> GetTotalTasksCompletedAsync(int challengeId);
    Task<int> GetTotalPhotosAddedAsync(int challengeId);
}
