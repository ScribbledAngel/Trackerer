using SQLite;

namespace Trackerer.Models;

public class Achievement
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int ChallengeId { get; set; }

    public AchievementType Type { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Icon { get; set; } = string.Empty;

    public bool IsUnlocked { get; set; }

    public DateTime? UnlockedDate { get; set; }
}
