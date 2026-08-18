using Trackerer.Data.Repositories;
using Trackerer.Models;

namespace Trackerer.Services;

public class PhotoService : IPhotoService
{
    private readonly IPhotoRepository _photoRepository;
    private readonly IDailyProgressRepository _dailyProgressRepository;
    private readonly IPermissionService _permissionService;
    private readonly ITaskService _taskService;
    private readonly string _photoStoragePath;

    public PhotoService(
        IPhotoRepository photoRepository,
        IDailyProgressRepository dailyProgressRepository,
        IPermissionService permissionService,
        ITaskService taskService)
    {
        _photoRepository = photoRepository;
        _dailyProgressRepository = dailyProgressRepository;
        _permissionService = permissionService;
        _taskService = taskService;
        _photoStoragePath = Path.Combine(FileSystem.AppDataDirectory, "Photos");

        // Ensure directory exists
        if (!Directory.Exists(_photoStoragePath))
        {
            Directory.CreateDirectory(_photoStoragePath);
        }
    }

    public async Task<Photo?> CapturePhotoAsync(int challengeId, DateTime date)
    {
        try
        {
            // Request camera permission
            var hasPermission = await _permissionService.RequestCameraPermissionAsync();
            if (!hasPermission)
            {
                return null;
            }

            if (MediaPicker.Default.IsCaptureSupported)
            {
                var photo = await MediaPicker.Default.CapturePhotoAsync();
                if (photo != null)
                {
                    return await SaveAndRecordPhotoAsync(challengeId, date, photo);
                }
            }
        }
        catch (Exception ex)
        {
            // Log error
            System.Diagnostics.Debug.WriteLine($"Error capturing photo: {ex.Message}");
        }

        return null;
    }

    public async Task<Photo?> SelectPhotoFromGalleryAsync(int challengeId, DateTime date)
    {
        try
        {
            // Request media permission
            var hasPermission = await _permissionService.RequestMediaPermissionAsync();
            if (!hasPermission)
            {
                return null;
            }

            var photo = await MediaPicker.Default.PickPhotoAsync();
            if (photo != null)
            {
                return await SaveAndRecordPhotoAsync(challengeId, date, photo);
            }
        }
        catch (Exception ex)
        {
            // Log error
            System.Diagnostics.Debug.WriteLine($"Error selecting photo: {ex.Message}");
        }

        return null;
    }

    public async Task<List<Photo>> GetPhotosForDateAsync(int challengeId, DateTime date)
    {
        return await _photoRepository.GetPhotosForDateAsync(challengeId, date);
    }

    public async Task<List<Photo>> GetPhotosForChallengeAsync(int challengeId)
    {
        return await _photoRepository.GetPhotosForChallengeAsync(challengeId);
    }

    public async Task<bool> UpdatePhotoCaptionAsync(int photoId, string caption)
    {
        var photo = await _photoRepository.GetByIdAsync(photoId);
        if (photo == null) return false;

        photo.Caption = caption;
        await _photoRepository.UpdateAsync(photo);
        return true;
    }

    public async Task<bool> DeletePhotoAsync(int photoId)
    {
        var photo = await _photoRepository.GetByIdAsync(photoId);
        if (photo == null) return false;

        // Delete physical file
        if (File.Exists(photo.FilePath))
        {
            File.Delete(photo.FilePath);
        }

        // Delete database record
        await _photoRepository.DeleteAsync(photo);

        // Update daily progress
        await UpdatePhotoCountAsync(photo.ChallengeId, photo.Date);

        return true;
    }

    public async Task<string> SavePhotoAsync(Stream photoStream, string fileName)
    {
        var filePath = Path.Combine(_photoStoragePath, fileName);

        using (var fileStream = File.Create(filePath))
        {
            await photoStream.CopyToAsync(fileStream);
        }

        return filePath;
    }

    private async Task<Photo> SaveAndRecordPhotoAsync(int challengeId, DateTime date, FileResult photoFile)
    {
        // Generate unique filename
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(photoFile.FileName)}";

        // Save photo to app storage
        string filePath;
        using (var stream = await photoFile.OpenReadAsync())
        {
            filePath = await SavePhotoAsync(stream, fileName);
        }

        // Create database record
        var photo = new Photo
        {
            ChallengeId = challengeId,
            Date = date.Date,
            FilePath = filePath,
            Caption = string.Empty,
            Timestamp = DateTime.Now
        };

        await _photoRepository.InsertAsync(photo);

        // Update daily progress
        await UpdatePhotoCountAsync(challengeId, date.Date);

        // Auto-complete any "photo" task (see ChallengeTask.AutoCompleteOnPhoto) for this day.
        await _taskService.SyncPhotoTaskCompletionsAsync(challengeId, date.Date);

        return photo;
    }

    private async Task UpdatePhotoCountAsync(int challengeId, DateTime date)
    {
        var photos = await _photoRepository.GetPhotosForDateAsync(challengeId, date.Date);
        var progress = await _dailyProgressRepository.GetProgressForDateAsync(challengeId, date.Date);

        if (progress != null)
        {
            progress.PhotoCount = photos.Count;
            progress.UpdatedAt = DateTime.Now;
            await _dailyProgressRepository.UpdateAsync(progress);
        }
    }
}
