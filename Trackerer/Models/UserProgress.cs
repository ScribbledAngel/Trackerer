using SQLite;

namespace Trackerer.Models;

public class UserProgress
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int ChallengeId { get; set; }

    public int CurrentXp { get; set; }

    public int CurrentLevel { get; set; } = 1;

    public int CurrentStreak { get; set; }

    public int LongestStreak { get; set; }

    public DateTime LastCompletionDate { get; set; }

    public DateTime UpdatedAt { get; set; }

    [Ignore]
    public int XpForNextLevel
    {
        get
        {
            // Formula: Level * 100 (can be customized)
            return CurrentLevel * 100;
        }
    }

    [Ignore]
    public double LevelProgress
    {
        get
        {
            var xpForCurrentLevel = (CurrentLevel - 1) * 100;
            var xpForNextLevel = CurrentLevel * 100;
            var xpInCurrentLevel = CurrentXp - xpForCurrentLevel;
            var xpNeededForLevel = xpForNextLevel - xpForCurrentLevel;

            if (xpNeededForLevel == 0) return 0;
            return Math.Min(100, (double)xpInCurrentLevel / xpNeededForLevel * 100);
        }
    }
}
