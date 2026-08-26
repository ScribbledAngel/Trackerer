using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public class PREntryRepository : Repository<PREntry>, IPREntryRepository
{
    public PREntryRepository(TrackererDbContext context) : base(context)
    {
    }

    public async Task<List<PREntry>> GetEntriesForTypeAsync(int prTypeId)
    {
        var entries = await GetAsync(e => e.PRTypeId == prTypeId);
        return entries.OrderBy(e => e.Date).ToList();
    }
}
