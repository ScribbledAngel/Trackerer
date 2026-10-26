using Trackerer.Data.Repositories;
using Trackerer.Models;

namespace Trackerer.Services;

public class TimelapseService : ITimelapseService
{
    private readonly IPhotoService _photoService;
    private readonly IPhotoAlignmentRepository _alignmentRepository;
    private readonly ITimelapseSettingsRepository _settingsRepository;
    private readonly IFaceDetectionService _faceDetectionService;
    private readonly IImageAlignmentService _imageAlignmentService;
    private readonly IVideoEncoderService _videoEncoderService;

    public TimelapseService(
        IPhotoService photoService,
        IPhotoAlignmentRepository alignmentRepository,
        ITimelapseSettingsRepository settingsRepository,
        IFaceDetectionService faceDetectionService,
        IImageAlignmentService imageAlignmentService,
        IVideoEncoderService videoEncoderService)
    {
        _photoService = photoService;
        _alignmentRepository = alignmentRepository;
        _settingsRepository = settingsRepository;
        _faceDetectionService = faceDetectionService;
        _imageAlignmentService = imageAlignmentService;
        _videoEncoderService = videoEncoderService;
    }

    public async Task<List<Photo>> GetOrderedPhotosAsync(int challengeId)
    {
        var photos = await _photoService.GetPhotosForChallengeAsync(challengeId);
        return photos
            .Where(p => p.FileExists)
            .OrderBy(p => p.Date)
            .ThenBy(p => p.Timestamp)
            .ToList();
    }

    public async Task<TimelapseSettings> GetOrCreateSettingsAsync(int challengeId)
    {
        var existing = await _settingsRepository.GetByChallengeIdAsync(challengeId);
        if (existing != null) return existing;

        var created = new TimelapseSettings { ChallengeId = challengeId, FrameDurationMs = 500 };
        await _settingsRepository.InsertAsync(created);
        return created;
    }

    public async Task SaveSettingsAsync(int challengeId, int? referencePhotoId, int frameDurationMs)
    {
        var settings = await GetOrCreateSettingsAsync(challengeId);
        settings.ReferencePhotoId = referencePhotoId;
        settings.FrameDurationMs = frameDurationMs;
        await _settingsRepository.UpsertAsync(settings);
    }

    public async Task<TimelapseGenerationResult> GenerateAsync(
        int challengeId,
        IProgress<TimelapseProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (!_videoEncoderService.IsSupported)
        {
            throw new NotSupportedException("Movie export isn't available on this platform yet.");
        }

        var photos = await GetOrderedPhotosAsync(challengeId);
        if (photos.Count == 0)
        {
            throw new InvalidOperationException("No photos found for this challenge.");
        }

        var settings = await GetOrCreateSettingsAsync(challengeId);
        var referencePhoto = photos.FirstOrDefault(p => p.Id == settings.ReferencePhotoId) ?? photos[^1];
        if (settings.ReferencePhotoId != referencePhoto.Id)
        {
            settings.ReferencePhotoId = referencePhoto.Id;
        }

        // Detect faces (cached per-photo — only computed once, ever, per photo).
        var alignmentsByPhotoId = new Dictionary<int, PhotoAlignment>();
        var facesDetectedCount = 0;
        for (var i = 0; i < photos.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var alignment = await GetOrComputeAlignmentAsync(photos[i]);
            alignmentsByPhotoId[photos[i].Id] = alignment;
            if (alignment.FaceFound) facesDetectedCount++;
            progress?.Report(new TimelapseProgress("Detecting faces", (double)(i + 1) / photos.Count));
        }

        var referenceAlignment = alignmentsByPhotoId[referencePhoto.Id];
        var referenceDetection = ToDetectionResult(referenceAlignment);
        var outputWidth = referenceAlignment.ImageWidth;
        var outputHeight = referenceAlignment.ImageHeight;

        var framesDir = Path.Combine(FileSystem.AppDataDirectory, "Timelapse", challengeId.ToString(), "frames");
        if (Directory.Exists(framesDir))
        {
            Directory.Delete(framesDir, recursive: true);
        }
        Directory.CreateDirectory(framesDir);

        var framePaths = new List<string>(photos.Count);
        for (var i = 0; i < photos.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var sourceDetection = ToDetectionResult(alignmentsByPhotoId[photos[i].Id]);
            var framePath = Path.Combine(framesDir, $"{i:0000}.png");
            await _imageAlignmentService.AlignAndSaveAsync(
                photos[i].FilePath, sourceDetection, referenceDetection, outputWidth, outputHeight, framePath);
            framePaths.Add(framePath);
            progress?.Report(new TimelapseProgress("Aligning photos", (double)(i + 1) / photos.Count));
        }

        var outputDir = Path.Combine(FileSystem.AppDataDirectory, "Timelapse", challengeId.ToString());
        var outputPath = Path.Combine(outputDir, "output.mp4");
        var encodeProgress = progress == null
            ? null
            : new Progress<double>(f => progress.Report(new TimelapseProgress("Encoding video", f)));

        await _videoEncoderService.EncodeAsync(
            framePaths, settings.FrameDurationMs, outputWidth, outputHeight, outputPath, encodeProgress, cancellationToken);

        settings.OutputFilePath = outputPath;
        settings.LastGeneratedAt = DateTime.Now;
        settings.LastGeneratedPhotoCount = photos.Count;
        await _settingsRepository.UpsertAsync(settings);

        return new TimelapseGenerationResult(outputPath, photos.Count, facesDetectedCount, photos.Count - facesDetectedCount);
    }

    private async Task<PhotoAlignment> GetOrComputeAlignmentAsync(Photo photo)
    {
        var existing = await _alignmentRepository.GetByPhotoIdAsync(photo.Id);
        if (existing != null) return existing;

        var detection = await _faceDetectionService.DetectAsync(photo.FilePath);
        var alignment = new PhotoAlignment
        {
            PhotoId = photo.Id,
            FaceFound = detection.FaceFound,
            ImageWidth = detection.ImageWidth,
            ImageHeight = detection.ImageHeight,
            FaceX = detection.FaceX,
            FaceY = detection.FaceY,
            FaceWidth = detection.FaceWidth,
            FaceHeight = detection.FaceHeight,
            LeftEyeX = detection.LeftEyeX,
            LeftEyeY = detection.LeftEyeY,
            RightEyeX = detection.RightEyeX,
            RightEyeY = detection.RightEyeY,
            ComputedAt = DateTime.Now,
        };
        await _alignmentRepository.UpsertAsync(alignment);
        return alignment;
    }

    private static FaceDetectionResult ToDetectionResult(PhotoAlignment a) => new(
        a.FaceFound, a.ImageWidth, a.ImageHeight, a.FaceX, a.FaceY, a.FaceWidth, a.FaceHeight,
        a.LeftEyeX, a.LeftEyeY, a.RightEyeX, a.RightEyeY);
}
