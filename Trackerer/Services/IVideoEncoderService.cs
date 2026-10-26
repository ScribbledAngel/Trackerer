namespace Trackerer.Services;

public interface IVideoEncoderService
{
    /// <summary>False on platforms without an encoder implementation yet (see
    /// <see cref="UnsupportedVideoEncoderService"/>) — the UI should disable movie generation
    /// and explain why rather than call <see cref="EncodeAsync"/> and catch the exception.</summary>
    bool IsSupported { get; }

    /// <summary>
    /// Encodes an ordered sequence of same-size PNG frames into an .mp4 at
    /// <paramref name="outputPath"/>, each frame held on screen for
    /// <paramref name="frameDurationMs"/>. Reports 0..1 progress as frames are submitted.
    /// </summary>
    Task<string> EncodeAsync(
        IReadOnlyList<string> framePaths,
        int frameDurationMs,
        int width,
        int height,
        string outputPath,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default);
}
