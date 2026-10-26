using Android.Graphics;
using Android.Media;

namespace Trackerer.Services;

/// <summary>
/// Encodes frames to H.264/mp4 using Android's built-in MediaCodec (Surface-input) + MediaMuxer
/// — no external encoder binary needed. Each frame is drawn onto the encoder's input Surface and
/// then the thread is held for that frame's intended duration: Android stamps a Surface-input
/// frame's presentation time from the real wall-clock moment it's posted, so there's no explicit
/// "hold for N ms" API at this level — the delay between posts *is* the duration.
/// </summary>
public class AndroidVideoEncoderService : IVideoEncoderService
{
    public bool IsSupported => true;

    public async Task<string> EncodeAsync(
        IReadOnlyList<string> framePaths,
        int frameDurationMs,
        int width,
        int height,
        string outputPath,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (framePaths.Count == 0)
        {
            throw new ArgumentException("No frames to encode.", nameof(framePaths));
        }

        if (File.Exists(outputPath))
        {
            File.Delete(outputPath);
        }

        await Task.Run(async () =>
        {
            var format = MediaFormat.CreateVideoFormat(MediaFormat.MimetypeVideoAvc, width, height)!;
            format.SetInteger(MediaFormat.KeyColorFormat, (int)MediaCodecCapabilities.Formatsurface);
            format.SetInteger(MediaFormat.KeyBitRate, Math.Max(1_000_000, width * height * 4));
            format.SetInteger(MediaFormat.KeyFrameRate, 30);
            format.SetInteger(MediaFormat.KeyIFrameInterval, 1);

            using var codec = MediaCodec.CreateEncoderByType(MediaFormat.MimetypeVideoAvc)!;
            codec.Configure(format, null, null, MediaCodecConfigFlags.Encode);
            using var inputSurface = codec.CreateInputSurface()!;
            codec.Start();

            using var muxer = new MediaMuxer(outputPath, MuxerOutputType.Mpeg4);
            var bufferInfo = new MediaCodec.BufferInfo();
            var trackIndex = -1;
            var muxerStarted = false;

            try
            {
                for (var i = 0; i < framePaths.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    using (var bitmap = BitmapFactory.DecodeFile(framePaths[i]))
                    {
                        var canvas = inputSurface.LockCanvas(null)!;
                        canvas.DrawColor(Android.Graphics.Color.Black);
                        canvas.DrawBitmap(bitmap!, 0, 0, null);
                        inputSurface.UnlockCanvasAndPost(canvas);
                    }

                    DrainEncoder(codec, muxer, bufferInfo, ref trackIndex, ref muxerStarted, endOfStream: false);
                    progress?.Report((double)(i + 1) / framePaths.Count);

                    await Task.Delay(frameDurationMs, cancellationToken);
                }

                DrainEncoder(codec, muxer, bufferInfo, ref trackIndex, ref muxerStarted, endOfStream: true);
            }
            finally
            {
                try { codec.Stop(); } catch { /* already in a bad state — nothing more to clean up */ }
                codec.Release();
                inputSurface.Release();
                if (muxerStarted)
                {
                    try { muxer.Stop(); } catch { /* best effort */ }
                }
                muxer.Release();
            }
        });

        return outputPath;
    }

    private static void DrainEncoder(
        MediaCodec codec,
        MediaMuxer muxer,
        MediaCodec.BufferInfo bufferInfo,
        ref int trackIndex,
        ref bool muxerStarted,
        bool endOfStream)
    {
        if (endOfStream)
        {
            codec.SignalEndOfInputStream();
        }

        while (true)
        {
            var outputBufferIndex = codec.DequeueOutputBuffer(bufferInfo, endOfStream ? 10_000 : 0);

            if ((MediaCodecInfoState)outputBufferIndex == MediaCodecInfoState.TryAgainLater)
            {
                if (!endOfStream) return;
                continue;
            }

            if ((MediaCodecInfoState)outputBufferIndex == MediaCodecInfoState.OutputFormatChanged)
            {
                if (muxerStarted)
                {
                    throw new InvalidOperationException("MediaCodec output format changed twice.");
                }

                trackIndex = muxer.AddTrack(codec.OutputFormat!);
                muxer.Start();
                muxerStarted = true;
                continue;
            }

            if (outputBufferIndex < 0)
            {
                continue;
            }

            var encodedData = codec.GetOutputBuffer(outputBufferIndex);
            if (encodedData == null)
            {
                codec.ReleaseOutputBuffer(outputBufferIndex, false);
                continue;
            }

            if ((bufferInfo.Flags & MediaCodecBufferFlags.CodecConfig) != 0)
            {
                // Config data is already carried by the track's format (added above) — nothing
                // to write to the muxer for this buffer.
                bufferInfo.Size = 0;
            }

            if (bufferInfo.Size != 0 && muxerStarted)
            {
                encodedData.Position(bufferInfo.Offset);
                encodedData.Limit(bufferInfo.Offset + bufferInfo.Size);
                muxer.WriteSampleData(trackIndex, encodedData, bufferInfo);
            }

            var isEndOfStream = (bufferInfo.Flags & MediaCodecBufferFlags.EndOfStream) != 0;
            codec.ReleaseOutputBuffer(outputBufferIndex, false);

            if (isEndOfStream)
            {
                return;
            }
        }
    }
}
