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
}
