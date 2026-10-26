using SkiaSharp;

namespace Trackerer.Services;

/// <summary>
/// Warps each source photo (scale/rotate/translate — a similarity transform, no perspective
/// distortion) so its detected face lands exactly where the reference photo's face sits. The
/// reference photo itself passes through this unchanged (identity transform) since its own
/// detection is used as the target. Output canvas size is fixed per call (the reference photo's
/// own dimensions, chosen by the caller) so every frame comes out the same size for the movie.
/// </summary>
public class ImageAlignmentService : IImageAlignmentService
{
    // How far outside the frame a wildly-off detection is allowed to scale before it's clamped —
    // guards against a tiny false-positive face box blowing a photo up to absurd size.
    private const double MinScale = 0.15;
    private const double MaxScale = 6.0;

    public Task AlignAndSaveAsync(
        string sourceImagePath,
        FaceDetectionResult sourceDetection,
        FaceDetectionResult referenceDetection,
        int outputWidth,
        int outputHeight,
        string outputPath)
    {
        return Task.Run(() =>
        {
            using var rawBitmap = DecodeNormalized(sourceImagePath);

            var source = GetAnchor(sourceDetection);
            var target = GetAnchor(referenceDetection);

            var scale = Math.Clamp(target.Metric / source.Metric, MinScale, MaxScale);
            var rotation = target.AngleRad - source.AngleRad;

            var toOrigin = SKMatrix.CreateTranslation((float)-source.AnchorX, (float)-source.AnchorY);
            var rotate = SKMatrix.CreateRotation((float)rotation);
            var scaleM = SKMatrix.CreateScale((float)scale, (float)scale);
            var toTarget = SKMatrix.CreateTranslation((float)target.AnchorX, (float)target.AnchorY);

            var matrix = SKMatrix.Concat(scaleM, toOrigin);
            matrix = SKMatrix.Concat(rotate, matrix);
            matrix = SKMatrix.Concat(toTarget, matrix);

            var info = new SKImageInfo(outputWidth, outputHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
            using var surface = SKSurface.Create(info);
            var canvas = surface.Canvas;
            canvas.Clear(SKColors.Black);
            canvas.SetMatrix(matrix);
            canvas.DrawBitmap(rawBitmap, 0, 0);

            using var image = surface.Snapshot();
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            using var fileStream = File.Create(outputPath);
            data.SaveTo(fileStream);
        });
    }

    private readonly record struct Anchor(double AnchorX, double AnchorY, double Metric, double AngleRad);

    private static Anchor GetAnchor(FaceDetectionResult d)
    {
        if (d.LeftEyeX is double lx && d.LeftEyeY is double ly && d.RightEyeX is double rx && d.RightEyeY is double ry)
        {
            var dx = rx - lx;
            var dy = ry - ly;
            return new Anchor((lx + rx) / 2.0, (ly + ry) / 2.0, Math.Sqrt(dx * dx + dy * dy), Math.Atan2(dy, dx));
        }

        if (d.FaceFound)
        {
            // No eyes detected (profile angle, sunglasses, low res) but a face box was found —
            // approximate interocular distance as ~46% of face width, a typical human proportion.
            return new Anchor(d.FaceX + d.FaceWidth / 2.0, d.FaceY + d.FaceHeight / 2.0, d.FaceWidth * 0.46, 0);
        }

        // No face at all — just centers the whole frame with no scale/rotation correction.
        return new Anchor(d.ImageWidth / 2.0, d.ImageHeight / 2.0, d.ImageWidth * 0.3, 0);
    }

    /// <summary>
    /// Decodes an image and bakes in its EXIF orientation. Emgu CV's face detection (via
    /// CvInvoke.Imread) auto-rotates to the "as viewed" orientation, but SkiaSharp's bitmap
    /// decode does not — without this, a portrait phone photo stored with an EXIF rotation flag
    /// would be drawn sideways relative to the detected face coordinates.
    /// </summary>
    private static SKBitmap DecodeNormalized(string path)
    {
        using var codec = SKCodec.Create(path);
        using var raw = SKBitmap.Decode(codec);

        return codec.EncodedOrigin switch
        {
            SKEncodedOrigin.TopRight => Flip(raw, flipX: true, flipY: false),
            SKEncodedOrigin.BottomRight => Rotate(raw, 180),
            SKEncodedOrigin.BottomLeft => Flip(raw, flipX: false, flipY: true),
            SKEncodedOrigin.RightTop => Rotate(raw, 90),
            SKEncodedOrigin.LeftBottom => Rotate(raw, 270),
            SKEncodedOrigin.LeftTop => FlipThenDispose(Rotate(raw, 270), flipX: true, flipY: false),
            SKEncodedOrigin.RightBottom => FlipThenDispose(Rotate(raw, 90), flipX: true, flipY: false),
            _ => raw.Copy(),
        };
    }

    private static SKBitmap Rotate(SKBitmap src, int degrees)
    {
        var swap = degrees == 90 || degrees == 270;
        var w = swap ? src.Height : src.Width;
        var h = swap ? src.Width : src.Height;
        var rotated = new SKBitmap(w, h);
        using var canvas = new SKCanvas(rotated);
        canvas.Translate(w / 2f, h / 2f);
        canvas.RotateDegrees(degrees);
        canvas.Translate(-src.Width / 2f, -src.Height / 2f);
        canvas.DrawBitmap(src, 0, 0);
        return rotated;
    }

    private static SKBitmap Flip(SKBitmap src, bool flipX, bool flipY)
    {
        var flipped = new SKBitmap(src.Width, src.Height);
        using var canvas = new SKCanvas(flipped);
        canvas.Scale(flipX ? -1 : 1, flipY ? -1 : 1, src.Width / 2f, src.Height / 2f);
        canvas.DrawBitmap(src, 0, 0);
        return flipped;
    }

    private static SKBitmap FlipThenDispose(SKBitmap intermediate, bool flipX, bool flipY)
    {
        using (intermediate)
        {
            return Flip(intermediate, flipX, flipY);
        }
    }
}
