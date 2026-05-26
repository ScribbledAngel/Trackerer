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
}
