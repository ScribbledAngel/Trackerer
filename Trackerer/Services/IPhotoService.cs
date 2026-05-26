using Trackerer.Models;

namespace Trackerer.Services;

public interface IPhotoService
{
    Task<Photo?> CapturePhotoAsync(int challengeId, DateTime date);
    Task<Photo?> SelectPhotoFromGalleryAsync(int challengeId, DateTime date);
    Task<List<Photo>> GetPhotosForDateAsync(int challengeId, DateTime date);
    Task<List<Photo>> GetPhotosForChallengeAsync(int challengeId);
    Task<bool> UpdatePhotoCaptionAsync(int photoId, string caption);
    Task<bool> DeletePhotoAsync(int photoId);
    Task<string> SavePhotoAsync(Stream photoStream, string fileName);
}
