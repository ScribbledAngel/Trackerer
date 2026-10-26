namespace FocusDot.Services;

/// <summary>
/// Everything the app remembers between sessions, kept in Preferences — there's
/// no database because there is barely any data: the next session length and a
/// few counters.
/// </summary>
public class FocusProgress
{
    public const int StartingSeconds = 5;
    public const int IncrementSeconds = 3;
    public const int MinSeconds = 3;
    public const int MaxSeconds = 2 * 60 * 60;

    const string NextSecondsKey = "next_seconds";
    const string SessionsKey = "sessions_completed";
    const string TotalSecondsKey = "total_seconds";
    const string BestSecondsKey = "best_seconds";
    const string StreakKey = "day_streak";
    const string LastDayKey = "last_session_day";

    public int NextSeconds
    {
        get => Preferences.Default.Get(NextSecondsKey, StartingSeconds);
        set => Preferences.Default.Set(NextSecondsKey, Math.Clamp(value, MinSeconds, MaxSeconds));
    }

    public int SessionsCompleted => Preferences.Default.Get(SessionsKey, 0);
    public int TotalSeconds => Preferences.Default.Get(TotalSecondsKey, 0);
    public int BestSeconds => Preferences.Default.Get(BestSecondsKey, 0);

    /// <summary>
    /// Consecutive days with at least one completed session. A streak whose last
    /// session was before yesterday has lapsed, so it reads as 0.
    /// </summary>
    public int DayStreak
    {
        get
        {
            var lastDay = LastSessionDay;
            if (lastDay is null || lastDay.Value < DateTime.Today.AddDays(-1))
                return 0;
            return Preferences.Default.Get(StreakKey, 0);
        }
    }

    DateTime? LastSessionDay
    {
        get
        {
            var ticks = Preferences.Default.Get(LastDayKey, 0L);
            return ticks == 0 ? null : new DateTime(ticks);
        }
    }

    /// <summary>
    /// Records a completed session and grows the next one by <see cref="IncrementSeconds"/>.
    /// Failed sessions are never recorded — the length simply stays put.
    /// </summary>
    public void RecordCompleted(int seconds)
    {
        var today = DateTime.Today;
        var lastDay = LastSessionDay;
        if (lastDay != today)
        {
            var streak = lastDay == today.AddDays(-1) ? Preferences.Default.Get(StreakKey, 0) + 1 : 1;
            Preferences.Default.Set(StreakKey, streak);
            Preferences.Default.Set(LastDayKey, today.Ticks);
        }

        Preferences.Default.Set(SessionsKey, SessionsCompleted + 1);
        Preferences.Default.Set(TotalSecondsKey, TotalSeconds + seconds);
        if (seconds > BestSeconds)
            Preferences.Default.Set(BestSecondsKey, seconds);

        NextSeconds = seconds + IncrementSeconds;
    }

    /// <summary>"23s", "1m 05s", "1h 02m".</summary>
    public static string Format(int seconds)
    {
        if (seconds < 60)
            return $"{seconds}s";
        if (seconds < 3600)
            return $"{seconds / 60}m {seconds % 60:00}s";
        return $"{seconds / 3600}h {seconds % 3600 / 60:00}m";
    }
}
