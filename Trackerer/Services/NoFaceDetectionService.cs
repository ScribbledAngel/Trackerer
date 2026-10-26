using SkiaSharp;

namespace Trackerer.Services;

/// <summary>
/// Registered on platforms without a face detector implementation yet (iOS, MacCatalyst,
/// Windows — only Android has one today, see Platforms/Android/AndroidFaceDetectionService.cs).
/// Always reports "no face found" rather than throwing, so ImageAlignmentService falls back to
/// a plain centered fit instead of the whole movie failing. Still reports the real (EXIF-
/// corrected) image dimensions — TimelapseService uses the reference photo's ImageWidth/Height
/// as the movie's canvas size regardless of whether a face was found in it.
/// </summary>
public class NoFaceDetectionService : IFaceDetectionService
{
    public Task<FaceDetectionResult> DetectAsync(string imagePath)
    {
        return Task.Run(() =>
        {
            using var codec = SKCodec.Create(imagePath);
            var swapped = codec.EncodedOrigin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
                or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
            var width = swapped ? codec.Info.Height : codec.Info.Width;
            var height = swapped ? codec.Info.Width : codec.Info.Height;

            return new FaceDetectionResult(false, width, height, 0, 0, 0, 0, null, null, null, null);
        });
    }
}
