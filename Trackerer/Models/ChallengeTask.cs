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

    /// <summary>Whether this is a plain checkbox task or a Pomodoro-style focus timer.</summary>
    public TaskType TaskType { get; set; } = TaskType.Standard;

    /// <summary>Minutes of focused work per repeat. Only used when <see cref="TaskType"/> is Pomodoro.</summary>
    public int PomodoroWorkMinutes { get; set; } = 25;

    /// <summary>Minutes of rest per repeat — can be 0. Only used when <see cref="TaskType"/> is Pomodoro.</summary>
    public int PomodoroRestMinutes { get; set; } = 5;

    /// <summary>How many work/rest repeats make up one day's completion. Only used when <see cref="TaskType"/> is Pomodoro.</summary>
    public int PomodoroRepeats { get; set; } = 4;

    /// <summary>Daily target amount to reach (e.g. 3 for "3L"). Only used when <see cref="TaskType"/> is Quantity.</summary>
    public double QuantityTarget { get; set; } = 1;

    /// <summary>Unit label for the quantity, e.g. "L", "glasses", "pages". Only used when <see cref="TaskType"/> is Quantity.</summary>
    public string QuantityUnit { get; set; } = string.Empty;

    public bool IsRequired { get; set; }

    /// <summary>Whether a daily local notification reminder is scheduled for this task.</summary>
    public bool ReminderEnabled { get; set; }

    /// <summary>Time of day the reminder fires, in minutes since midnight (e.g. 480 = 8:00 AM).
    /// Stored as an int rather than TimeSpan/TimeOnly for sqlite-net-pcl compatibility.</summary>
    public int ReminderMinuteOfDay { get; set; } = 480;

    [Ignore]
    public TimeSpan ReminderTime => TimeSpan.FromMinutes(ReminderMinuteOfDay);

    /// <summary>
    /// When true, this task is automatically marked complete for a day the moment a photo
    /// is captured or selected for that day — no manual checkbox tap needed.
    /// </summary>
    public bool AutoCompleteOnPhoto { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    [Ignore]
    public bool IsPomodoro => TaskType == TaskType.Pomodoro;

    [Ignore]
    public string PomodoroSummaryText => PomodoroRestMinutes > 0
        ? $"{PomodoroWorkMinutes}m work / {PomodoroRestMinutes}m rest x{PomodoroRepeats}"
        : $"{PomodoroWorkMinutes}m work x{PomodoroRepeats}";

    [Ignore]
    public bool IsQuantity => TaskType == TaskType.Quantity;

    [Ignore]
    public string QuantitySummaryText => $"Target: {QuantityTarget:0.##} {QuantityUnit}";
}
