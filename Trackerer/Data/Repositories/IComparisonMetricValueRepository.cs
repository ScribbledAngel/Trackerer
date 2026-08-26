using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public interface IComparisonMetricValueRepository : IRepository<ComparisonMetricValue>
{
    Task<List<ComparisonMetricValue>> GetValuesForTypeAsync(int comparisonMetricTypeId);
}
