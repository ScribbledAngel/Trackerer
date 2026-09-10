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
    /// The last calendar day that has been finalized (pass/fail decided) for a missed
    /// required task. Used so <see cref="Services.ChallengeService.FinalizeDayAsync"/> only
    /// evaluates each past day once, even if the app is opened multiple times per day —
    /// see <see cref="Services.ChallengeService.GetPendingCatchUpDateAsync"/>.
    /// </summary>
    public DateTime LastResetCheckDate { get; set; }

    /// <summary>
    /// Lifetime stat: how many times a required task has been missed on a finalized day
    /// (see <see cref="Services.ChallengeService.FinalizeDayAsync"/>). Purely informational —
    /// it no longer drives the day count; see <see cref="Services.ChallengeService.GetCurrentDayAsync"/>.
    /// </summary>
    public int RestartCount { get; set; }
}
