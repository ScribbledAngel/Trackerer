using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public interface IPhotoAlignmentRepository : IRepository<PhotoAlignment>
{
    Task<PhotoAlignment?> GetByPhotoIdAsync(int photoId);

    /// <summary>Inserts or updates the alignment row for a given photo (keyed on PhotoId).</summary>
    Task UpsertAsync(PhotoAlignment alignment);
}
