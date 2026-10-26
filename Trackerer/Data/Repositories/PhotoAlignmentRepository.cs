using Trackerer.Models;

namespace Trackerer.Data.Repositories;

public class PhotoAlignmentRepository : Repository<PhotoAlignment>, IPhotoAlignmentRepository
{
    public PhotoAlignmentRepository(TrackererDbContext context) : base(context)
    {
    }

    public async Task<PhotoAlignment?> GetByPhotoIdAsync(int photoId)
    {
        return await GetFirstOrDefaultAsync(a => a.PhotoId == photoId);
    }

    public async Task UpsertAsync(PhotoAlignment alignment)
    {
        var existing = await GetByPhotoIdAsync(alignment.PhotoId);
        if (existing == null)
        {
            await InsertAsync(alignment);
        }
        else
        {
            alignment.Id = existing.Id;
            await UpdateAsync(alignment);
        }
    }
}
