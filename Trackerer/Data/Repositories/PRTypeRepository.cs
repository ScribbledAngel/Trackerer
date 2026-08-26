using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public class PRTypeRepository : Repository<PRType>, IPRTypeRepository
{
    public PRTypeRepository(TrackererDbContext context) : base(context)
    {
    }

    public async Task<List<PRType>> GetAllOrderedAsync()
    {
        var types = await GetAllAsync();
        return types.OrderBy(t => t.Name).ToList();
    }
}
