using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public interface IPRTypeRepository : IRepository<PRType>
{
    Task<List<PRType>> GetAllOrderedAsync();
}
