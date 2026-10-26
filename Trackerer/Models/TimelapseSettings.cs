using SQLite;

namespace Trackerer.Models;

/// <summary>
/// One challenge's saved preferences for its progress-photo movie, plus a pointer to the most
/// recently generated output file. Persisted so re-opening the Timelapse page remembers the
/// chosen reference photo and timing instead of asking again.
/// </summary>
public class TimelapseSettings
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed(Unique = true)]
    public int ChallengeId { get; set; }

    /// <summary>The photo every other frame is aligned to. Null until the user picks one.</summary>
    public int? ReferencePhotoId { get; set; }

    public int FrameDurationMs { get; set; } = 500;

    public string? OutputFilePath { get; set; }
    public DateTime? LastGeneratedAt { get; set; }
    public int LastGeneratedPhotoCount { get; set; }
}
