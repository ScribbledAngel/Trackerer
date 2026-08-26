using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public class ComparisonMetricValueRepository : Repository<ComparisonMetricValue>, IComparisonMetricValueRepository
{
    public ComparisonMetricValueRepository(TrackererDbContext context) : base(context)
    {
    }

    public async Task<List<ComparisonMetricValue>> GetValuesForTypeAsync(int comparisonMetricTypeId)
    {
        var values = await GetAsync(v => v.ComparisonMetricTypeId == comparisonMetricTypeId);
        return values.OrderBy(v => v.SortOrder).ToList();
    }
}
