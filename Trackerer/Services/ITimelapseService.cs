using Trackerer.Models;

namespace Trackerer.Services;

public record TimelapseProgress(string Stage, double Fraction);

public record TimelapseGenerationResult(string OutputFilePath, int TotalPhotos, int FacesDetectedCount, int FallbackCount);

public interface ITimelapseService
{
    /// <summary>All photos for the challenge that still exist on disk, oldest first.</summary>
    Task<List<Photo>> GetOrderedPhotosAsync(int challengeId);

    /// <summary>The challenge's saved timelapse preferences, creating a default row if none exists yet.</summary>
    Task<TimelapseSettings> GetOrCreateSettingsAsync(int challengeId);

    Task SaveSettingsAsync(int challengeId, int? referencePhotoId, int frameDurationMs);

    /// <summary>
    /// Detects faces (using cached results where available), aligns every photo to the chosen
    /// reference photo's face position/size/tilt, and encodes the result as an mp4. Throws
    /// <see cref="NotSupportedException"/> up front on a platform with no video encoder yet,
    /// and <see cref="InvalidOperationException"/> if the challenge has no usable photos.
    /// </summary>
    Task<TimelapseGenerationResult> GenerateAsync(
        int challengeId,
        IProgress<TimelapseProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
