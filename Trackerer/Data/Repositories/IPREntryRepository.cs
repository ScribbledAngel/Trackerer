using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public interface IPREntryRepository : IRepository<PREntry>
{
    Task<List<PREntry>> GetEntriesForTypeAsync(int prTypeId);
}
