namespace Trackerer.Models;

/// <summary>
/// The kind of value a <see cref="PRType"/> tracks. Purely descriptive/organizational — the
/// actual unit label is a free-typed string on the PRType itself (e.g. "kg" vs "lb" both fall
/// under Weight), so this doesn't need to be exhaustive.
/// </summary>
public enum PRMetricType
{
    Weight,
    Time,
    Distance,
    Other
}
