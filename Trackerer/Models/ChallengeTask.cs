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

    /// <summary>Which of Preset/Custom/Drawing <see cref="Icon"/>, <see cref="CustomIconText"/>,
    /// or <see cref="IconDrawingData"/> should actually be rendered for this task.</summary>
    public IconKind IconKind { get; set; } = IconKind.Preset;

    /// <summary>Free-typed icon text/emoji, used when <see cref="IconKind"/> is Custom.</summary>
    public string? CustomIconText { get; set; }

    /// <summary>Serialized <see cref="Drawing.IconStrokes"/> JSON, used when <see cref="IconKind"/> is Drawing.</summary>
    public string? IconDrawingData { get; set; }

    public int XpReward { get; set; }

    public bool IsRequired { get; set; }

    /// <summary>
    /// When true, this task is automatically marked complete for a day the moment a photo
    /// is captured or selected for that day — no manual checkbox tap needed.
    /// </summary>
    public bool AutoCompleteOnPhoto { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
}
