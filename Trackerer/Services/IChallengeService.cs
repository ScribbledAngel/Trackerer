using Trackerer.Models;

namespace Trackerer.Services;

public interface IChallengeService
{
    Task<Challenge?> GetActiveChallengeAsync();
    Task<Challenge?> GetChallengeByIdAsync(int id);
    Task<List<Challenge>> GetAllChallengesAsync();
    Task<int> CreateChallengeAsync(string name, int durationDays);
    Task<int> UpdateChallengeAsync(Challenge challenge);
    Task<bool> EndChallengeAsync(int challengeId);
    Task InitializeUserProgressAsync(int challengeId);

    /// <summary>
    /// Returns the oldest elapsed day that hasn't yet been finalized (pass/fail decided) for
    /// the active challenge, or null if there's nothing pending (fully caught up, or today is
    /// the only unfinalized day and it isn't over yet). Doesn't change anything — pure lookup.
    /// </summary>
    Task<DateTime?> GetPendingCatchUpDateAsync(int challengeId);

    /// <summary>
    /// Silently finalizes every pending day that already had all its required tasks done at
    /// the time, in order, and stops at the first pending day that still needs the user's
    /// attention (an incomplete required task) — returning that date so the UI can show a
    /// catch-up screen for it. Returns null once there's nothing left pending. Call
    /// <see cref="FinalizeDayAsync"/> once the user has had a chance to fix the returned day,
    /// then call this again to continue advancing past any further pending days.
    /// </summary>
    Task<DateTime?> AdvanceCatchUpAsync(int challengeId);

    /// <summary>
    /// Finalizes one specific day: if every required task is complete (whether checked off at
    /// the time or retroactively since), the day passes and is marked resolved. Otherwise the
    /// challenge restarts at Day 1 (strict 75Hard rule) as of today. Returns true if a restart
    /// just happened.
    /// </summary>
    Task<bool> FinalizeDayAsync(int challengeId, DateTime date);
}
