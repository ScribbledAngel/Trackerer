using SQLite;

namespace Trackerer.Models;

public class ChallengeTask
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int ChallengeId { get; set; }

    public string Name { get; set; } = string.Empty;

    public TaskIcon Icon { get; set; }

    public int XpReward { get; set; }

    public bool IsRequired { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
}
