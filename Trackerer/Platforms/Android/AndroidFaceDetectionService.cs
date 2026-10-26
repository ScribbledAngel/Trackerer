using Android.Graphics;
using Android.Media;

namespace Trackerer.Services;

/// <summary>
/// Face detection using Android's own built-in face detector (android.media.FaceDetector) —
/// part of the OS itself, so there's no separate native library to bundle or load. This
/// replaces an earlier attempt with Emgu CV (OpenCV), whose bundled native library failed to
/// load on newer devices/Android versions.
/// </summary>
public class AndroidFaceDetectionService : IFaceDetectionService
{
    // FaceDetector wants a modestly-sized bitmap (its docs recommend keeping it small for
    // speed) and only needs enough resolution to locate eyes, not full detail.
    private const int DetectionMaxDimension = 400;

    public Task<FaceDetectionResult> DetectAsync(string imagePath)
    {
        return Task.Run(() =>
        {
            var orientation = ReadExifOrientation(imagePath);

            using var boundsOptions = new BitmapFactory.Options { InJustDecodeBounds = true };
            BitmapFactory.DecodeFile(imagePath, boundsOptions);
            var rawWidth = boundsOptions.OutWidth;
            var rawHeight = boundsOptions.OutHeight;
            if (rawWidth <= 0 || rawHeight <= 0)
            {
                return new FaceDetectionResult(false, 0, 0, 0, 0, 0, 0, null, null, null, null);
            }

            var swapped = orientation is 6 or 8; // 90°/270° rotations swap width and height
            var fullWidth = swapped ? rawHeight : rawWidth;
            var fullHeight = swapped ? rawWidth : rawHeight;

            var sampleSize = 1;
            while (Math.Max(rawWidth, rawHeight) / (sampleSize * 2) >= DetectionMaxDimension)
            {
                sampleSize *= 2;
            }

            using var sampleOptions = new BitmapFactory.Options { InSampleSize = sampleSize };
            using var sampled = BitmapFactory.DecodeFile(imagePath, sampleOptions);
            if (sampled == null)
            {
                return new FaceDetectionResult(false, fullWidth, fullHeight, 0, 0, 0, 0, null, null, null, null);
            }

            using var rotated = ApplyOrientation(sampled, orientation);

            // android.media.FaceDetector requires an even width, RGB_565, and a bitmap whose
            // dimensions exactly match what the detector was constructed with.
            var detectWidth = rotated.Width - (rotated.Width % 2);
            var detectHeight = rotated.Height;
            using var cropped = detectWidth == rotated.Width
                ? rotated.Copy(rotated.GetConfig()!, false)!
                : Bitmap.CreateBitmap(rotated, 0, 0, detectWidth, detectHeight)!;
            using var detectBitmap = cropped.Copy(Bitmap.Config.Rgb565!, false)!;

            var faces = new FaceDetector.Face[5];
            int faceCount;
            using (var detector = new FaceDetector(detectWidth, detectHeight, faces.Length))
            {
                faceCount = detector.FindFaces(detectBitmap, faces);
            }

            if (faceCount <= 0)
            {
                return new FaceDetectionResult(false, fullWidth, fullHeight, 0, 0, 0, 0, null, null, null, null);
            }

            // The most prominent (widest-set eyes, i.e. closest/largest) face is taken as the
            // subject — relevant when a photo catches someone else in the background.
            var best = faces.Take(faceCount).OrderByDescending(f => f.EyesDistance()).First();
            var midPoint = new Android.Graphics.PointF();
            best.GetMidPoint(midPoint);
            var eyesDistance = best.EyesDistance();

            // Scale from the downscaled detection bitmap back up to the full EXIF-corrected
            // image's own pixel coordinates.
            var scale = (double)fullWidth / detectWidth;
            var midX = midPoint.X * scale;
            var midY = midPoint.Y * scale;
            var halfEyes = eyesDistance * scale / 2.0;

            return new FaceDetectionResult(
                FaceFound: true,
                ImageWidth: fullWidth,
                ImageHeight: fullHeight,
                FaceX: midX - halfEyes / 0.46,
                FaceY: midY - halfEyes / 0.46,
                FaceWidth: halfEyes * 2 / 0.46,
                FaceHeight: halfEyes * 2 / 0.46,
                LeftEyeX: midX - halfEyes,
                LeftEyeY: midY,
                RightEyeX: midX + halfEyes,
                RightEyeY: midY);
        });
    }

    /// <summary>Standard EXIF orientation tag value (1 = normal; 3/6/8 = 180°/90°/270°). Only
    /// the four common phone-camera rotations are handled — rare mirrored variants (2/4/5/7)
    /// are treated as normal, same simplification as the SkiaSharp-side alignment step.</summary>
    private static int ReadExifOrientation(string imagePath)
    {
        try
        {
            using var exif = new ExifInterface(imagePath);
            return exif.GetAttributeInt(ExifInterface.TagOrientation, 1);
        }
        catch
        {
            return 1;
        }
    }

    private static Bitmap ApplyOrientation(Bitmap bitmap, int orientation)
    {
        var degrees = orientation switch
        {
            3 => 180f,
            6 => 90f,
            8 => 270f,
            _ => 0f,
        };

        if (degrees == 0f)
        {
            return bitmap.Copy(bitmap.GetConfig()!, false)!;
        }

        var matrix = new Matrix();
        matrix.PostRotate(degrees);
        return Bitmap.CreateBitmap(bitmap, 0, 0, bitmap.Width, bitmap.Height, matrix, true)!;
    }
}
