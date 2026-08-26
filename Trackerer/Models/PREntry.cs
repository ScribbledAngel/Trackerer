using SQLite;

namespace Trackerer.Models;

/// <summary>One logged data point for a <see cref="PRType"/>, optionally tagged with a single comparison metric value.</summary>
public class PREntry
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int PRTypeId { get; set; }

    public double Value { get; set; }

    public DateTime Date { get; set; }

    public string? Notes { get; set; }

    /// <summary>
    /// Optional single tag from a <see cref="ComparisonMetricValue"/>'s configurable list
    /// (e.g. "Night Shift"). Null if this entry isn't tagged.
    /// </summary>
    public int? ComparisonMetricValueId { get; set; }

    /// <summary>Optional "how did it feel?" reaction — drives the difficulty-adjustment suggestion.</summary>
    public PRDifficulty? Difficulty { get; set; }

    public DateTime CreatedAt { get; set; }
}
