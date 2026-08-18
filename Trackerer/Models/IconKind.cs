namespace Trackerer.Models;

/// <summary>
/// How a <see cref="ChallengeTask"/>'s icon should be rendered.
/// </summary>
public enum IconKind
{
    /// <summary>One of the built-in <see cref="TaskIcon"/> emoji glyphs.</summary>
    Preset,

    /// <summary>Any free-typed text or emoji the user chose.</summary>
    Custom,

    /// <summary>A small hand-drawn line sketch (see <see cref="Drawing.IconStrokes"/>).</summary>
    Drawing
}
