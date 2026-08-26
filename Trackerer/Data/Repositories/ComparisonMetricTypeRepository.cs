using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public class ComparisonMetricTypeRepository : Repository<ComparisonMetricType>, IComparisonMetricTypeRepository
{
    public ComparisonMetricTypeRepository(TrackererDbContext context) : base(context)
    {
    }

    public async Task<List<ComparisonMetricType>> GetAllOrderedAsync()
    {
        var types = await GetAllAsync();
        return types.OrderBy(t => t.Name).ToList();
    }
}
