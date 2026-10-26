namespace Trackerer.Services;

public interface IImageAlignmentService
{
    /// <summary>
    /// Renders <paramref name="sourceImagePath"/> onto a canvas of exactly
    /// <paramref name="outputWidth"/>x<paramref name="outputHeight"/>, scaled/rotated/translated
    /// so its face lines up with the one described by <paramref name="referenceDetection"/> (eye
    /// positions if both images have them, otherwise the face box; a raw centered fit if no face
    /// was found at all), then saves the result as a PNG at <paramref name="outputPath"/>.
    /// </summary>
    Task AlignAndSaveAsync(
        string sourceImagePath,
        FaceDetectionResult sourceDetection,
        FaceDetectionResult referenceDetection,
        int outputWidth,
        int outputHeight,
        string outputPath);
}
