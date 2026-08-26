using SQLite;

namespace Trackerer.Models;

public class TaskCompletion
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int TaskId { get; set; }

    [Indexed]
    public DateTime Date { get; set; }

    public bool Completed { get; set; }

    public DateTime? CompletedAt { get; set; }

    public int XpEarned { get; set; }

    /// <summary>
    /// For Pomodoro tasks: how many of <see cref="ChallengeTask.PomodoroRepeats"/> have been
    /// completed today. <see cref="Completed"/> becomes true once this reaches the target.
    /// Unused (stays 0) for Standard tasks.
    /// </summary>
    public int RepeatsCompleted { get; set; }

    /// <summary>
    /// For Quantity tasks: the running total logged today. <see cref="Completed"/> becomes
    /// true once this reaches <see cref="ChallengeTask.QuantityTarget"/>. Unused for other task types.
    /// </summary>
    public double QuantityLogged { get; set; }

    /// <summary>
    /// For Quantity tasks: JSON-serialized <see cref="QuantityLog"/> of the individual amounts
    /// logged today, so the Tasks page can show/undo each one. Unused for other task types.
    /// </summary>
    public string? QuantityLogJson { get; set; }
}
