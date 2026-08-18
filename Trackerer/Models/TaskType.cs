namespace Trackerer.Models;

/// <summary>How a <see cref="ChallengeTask"/> is completed.</summary>
public enum TaskType
{
    /// <summary>A plain checkbox task — tap to mark complete.</summary>
    Standard,

    /// <summary>
    /// A focus-timer task: a number of work/rest repeats. Each repeat auto-completes only if
    /// the user stays on the live session screen for the whole work period — leaving during
    /// work fails that repeat. See <see cref="ChallengeTask.PomodoroWorkMinutes"/>,
    /// <see cref="ChallengeTask.PomodoroRestMinutes"/>, <see cref="ChallengeTask.PomodoroRepeats"/>.
    /// </summary>
    Pomodoro
}
