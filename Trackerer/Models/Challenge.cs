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

    /// <summary>
    /// The last calendar date this challenge was checked for a missed-required-task reset.
    /// Used so <see cref="Services.ChallengeService.CheckAndApplyDailyResetAsync"/> only
    /// evaluates each past day once, even if the app is opened multiple times per day.
    /// </summary>
    public DateTime LastResetCheckDate { get; set; }

    /// <summary>
    /// How many times this challenge has been restarted back to Day 1 after a missed
    /// required task (strict 75Hard rule).
    /// </summary>
    public int RestartCount { get; set; }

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
