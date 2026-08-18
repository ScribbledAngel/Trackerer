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
}
