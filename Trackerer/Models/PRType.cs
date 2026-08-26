using SQLite;

namespace Trackerer.Models;

/// <summary>
/// A configurable exercise/record definition, e.g. "Bench Press" (Weight, kg) or
/// "Plank" (Time, sec). Fully user-editable — add/edit/delete via the PR Tracker's Manage screen.
/// </summary>
public class PRType
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public PRMetricType MetricType { get; set; } = PRMetricType.Weight;

    /// <summary>Free-typed unit label shown next to values, e.g. "kg", "sec", "km", "reps".</summary>
    public string Unit { get; set; } = string.Empty;

    /// <summary>
    /// True for records where a smaller number is the achievement (e.g. a 5k run time).
    /// False (default) for records where bigger is better (e.g. bench press weight, plank hold time).
    /// </summary>
    public bool LowerIsBetter { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }
}
