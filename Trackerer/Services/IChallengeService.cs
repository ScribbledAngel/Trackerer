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
    /// <see cref="GetPendingCatchUpDateAsync"/>): marks it resolved so it isn't asked about
    /// again. Returns true if it still had an incomplete required task (which naturally shows
    /// up as a broken streak once <see cref="GetCurrentDayAsync"/>/the streak recompute next
    /// run), false if every required task was complete (checked off at the time or
    /// retroactively since).
    /// </summary>
    Task<bool> FinalizeDayAsync(int challengeId, DateTime date);

    /// <summary>
    /// The challenge's current day number: however many consecutive required-complete days
    /// you're on (the current streak) plus the day you're currently working on, capped at the
    /// challenge's Duration. Deliberately not calendar-based — a day missed further back than
    /// yesterday doesn't keep counting against you once the streak has since recovered.
    /// </summary>
    Task<int> GetCurrentDayAsync(int challengeId);

    /// <summary>
    /// The projected finish date if the current streak holds: today + however many days of
    /// Duration remain past the current day number. Recalculates every time it's called (it's
    /// not a stored field) so it moves whenever <see cref="GetCurrentDayAsync"/> does, rather
    /// than sitting fixed at the original start date once a required task has ever been missed.
    /// </summary>
    Task<DateTime> GetProjectedEndDateAsync(int challengeId);
}
