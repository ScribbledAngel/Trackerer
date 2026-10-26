using SQLite;

namespace Trackerer.Models;

/// <summary>
/// Cached face-detection result for one <see cref="Photo"/>, in that photo's own source-pixel
/// coordinates. Computed once by FaceDetectionService and reused every time a timelapse is
/// (re)generated, so re-rendering a movie doesn't re-run detection on every photo again.
/// </summary>
public class PhotoAlignment
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed(Unique = true)]
    public int PhotoId { get; set; }

    public bool FaceFound { get; set; }

    public int ImageWidth { get; set; }
    public int ImageHeight { get; set; }

    // Face bounding box, in source-image pixels.
    public double FaceX { get; set; }
    public double FaceY { get; set; }
    public double FaceWidth { get; set; }
    public double FaceHeight { get; set; }

    // Eye centers, in source-image pixels — null when a face was found but no eyes were
    // (e.g. side profile, sunglasses). Alignment falls back to the face box alone then.
    public double? LeftEyeX { get; set; }
    public double? LeftEyeY { get; set; }
    public double? RightEyeX { get; set; }
    public double? RightEyeY { get; set; }

    public DateTime ComputedAt { get; set; }
}
