namespace Trackerer.Services;

/// <summary>Raw face/eye detection result for one image, in that image's own pixel coordinates.</summary>
public record FaceDetectionResult(
    bool FaceFound,
    int ImageWidth,
    int ImageHeight,
    double FaceX,
    double FaceY,
    double FaceWidth,
    double FaceHeight,
    double? LeftEyeX,
    double? LeftEyeY,
    double? RightEyeX,
    double? RightEyeY);

public interface IFaceDetectionService
{
    /// <summary>
    /// Runs face + eye detection on the image at <paramref name="imagePath"/>. Cheap to call
    /// repeatedly — does CPU-bound work on a background thread — but callers doing this for a
    /// whole challenge's worth of photos should still cache the result (see
    /// Data.Repositories.IPhotoAlignmentRepository) rather than re-detecting every time.
    /// </summary>
    Task<FaceDetectionResult> DetectAsync(string imagePath);
}
