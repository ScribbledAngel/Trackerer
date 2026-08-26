namespace Trackerer.Models;

/// <summary>
/// An optional "how did it feel?" reaction logged with a PR entry, used to suggest whether the
/// difficulty (weight, pace, etc.) should change next time.
/// </summary>
public enum PRDifficulty
{
    Easy,
    Good,
    Hard
}
