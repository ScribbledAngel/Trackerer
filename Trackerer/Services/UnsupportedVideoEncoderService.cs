namespace Trackerer.Services;

/// <summary>
/// Registered on platforms without a native video-encoder implementation yet (iOS, MacCatalyst,
/// Windows — only Android has one today, see Platforms/Android/AndroidVideoEncoderService.cs).
/// </summary>
public class UnsupportedVideoEncoderService : IVideoEncoderService
{
    public bool IsSupported => false;

    public Task<string> EncodeAsync(
        IReadOnlyList<string> framePaths,
        int frameDurationMs,
        int width,
        int height,
        string outputPath,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Movie export isn't available on this platform yet.");
    }
}
