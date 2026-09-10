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
    /// Returns yesterday (the most recently fully-elapsed day) if it hasn't been finalized
    /// (pass/fail decided) yet, or null if there's nothing pending. Only ever considers
    /// yesterday — an older gap that was never addressed at the time (the app wasn't opened
    /// for a few days, say) isn't retroactively held against the challenge as long as
    /// yesterday itself checks out. Doesn't change anything — pure lookup.
    /// </summary>
    Task<DateTime?> GetPendingCatchUpDateAsync(int challengeId);

    /// <summary>
    /// If yesterday is pending and already had every required task done, silently finalizes it
    /// and returns null. If yesterday is pending and still needs the user's attention (an
    /// incomplete required task), returns that date so the UI can show a catch-up screen for
    /// it — call <see cref="FinalizeDayAsync"/> once the user has had a chance to fix it.
    /// Returns null if there's nothing pending at all.
    /// </summary>
    Task<DateTime?> AdvanceCatchUpAsync(int challengeId);

    /// <summary>
    /// Finalizes one specific day (in practice always yesterday, per
    /// <see cref="GetPendingCatchUpDateAsync"/>): if every required task is complete (whether
    /// checked off at the time or retroactively since), the day passes and is marked resolved.
    /// Otherwise the challenge restarts at Day 1 (strict 75Hard rule) as of today. Returns true
    /// if a restart just happened.
    /// </summary>
    Task<bool> FinalizeDayAsync(int challengeId, DateTime date);
}
