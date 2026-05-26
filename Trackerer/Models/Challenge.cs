using SQLite;

namespace Trackerer.Models;

public class Challenge
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public int Duration { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    [Ignore]
    public int CurrentDay
    {
        get
        {
            if (!IsActive) return 0;
            var days = (DateTime.Today - StartDate.Date).Days + 1;
            return Math.Max(1, Math.Min(days, Duration));
        }
    }

    [Ignore]
    public int DaysRemaining
    {
        get
        {
            if (!IsActive) return 0;
            var remaining = (EndDate.Date - DateTime.Today).Days;
            return Math.Max(0, remaining);
        }
    }
}
