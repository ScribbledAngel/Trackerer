using SQLite;

namespace Trackerer.Models;

public class DailyProgress
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int ChallengeId { get; set; }

    [Indexed]
    public DateTime Date { get; set; }

    public int TasksCompleted { get; set; }

    public int TasksTotal { get; set; }

    /// <summary>How many of that day's active REQUIRED tasks were completed. Drives the
    /// streak (see <see cref="IsRequiredComplete"/>) — optional tasks don't count either way,
    /// matching the "must complete for streak" flag on <see cref="ChallengeTask.IsRequired"/>.</summary>
    public int RequiredTasksCompleted { get; set; }

    /// <summary>How many active tasks were required that day. See <see cref="RequiredTasksCompleted"/>.</summary>
    public int RequiredTasksTotal { get; set; }

    public int XpEarned { get; set; }

    public int PhotoCount { get; set; }

    public DateTime UpdatedAt { get; set; }

    [Ignore]
    public double CompletionPercentage
    {
        get
        {
            if (TasksTotal == 0) return 0;
            return (double)TasksCompleted / TasksTotal * 100;
        }
    }

    [Ignore]
    public bool IsComplete => TasksTotal > 0 && TasksCompleted == TasksTotal;

    /// <summary>Whether every REQUIRED task was completed that day — this, not
    /// <see cref="IsComplete"/>, is what counts toward the streak, so an optional task left
    /// undone doesn't break it.</summary>
    [Ignore]
    public bool IsRequiredComplete => RequiredTasksTotal > 0 && RequiredTasksCompleted >= RequiredTasksTotal;
}
