using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public interface IComparisonMetricTypeRepository : IRepository<ComparisonMetricType>
{
    Task<List<ComparisonMetricType>> GetAllOrderedAsync();
}
