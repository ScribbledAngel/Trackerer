namespace Trackerer.Models;

/// <summary>
/// Maps each built-in <see cref="TaskIcon"/> to an actual emoji glyph. Previously the UI just
/// called .ToString() on the enum, so tasks showed literal text like "Dumbbell" instead of a
/// picture — this is what real icons render from.
/// </summary>
public static class TaskIconGlyphs
{
    private static readonly Dictionary<TaskIcon, string> Glyphs = new()
    {
        [TaskIcon.Default] = "🔘",
        [TaskIcon.Star] = "⭐",
        [TaskIcon.Heart] = "❤️",
        [TaskIcon.Fire] = "🔥",
        [TaskIcon.Trophy] = "🏆",
        [TaskIcon.Target] = "🎯",
        [TaskIcon.Check] = "✅",
        [TaskIcon.Book] = "📖",
        [TaskIcon.Dumbbell] = "🏋️",
        [TaskIcon.Water] = "💧",
        [TaskIcon.Apple] = "🍎",
        [TaskIcon.Moon] = "🌙",
        [TaskIcon.Sun] = "☀️",
        [TaskIcon.Music] = "🎵",
        [TaskIcon.Camera] = "📷",
        [TaskIcon.Pencil] = "✏️",
        [TaskIcon.Brain] = "🧠",
        [TaskIcon.Run] = "🏃",
        [TaskIcon.Meditate] = "🧘",
        [TaskIcon.Code] = "💻",
    };

    public static string GetGlyph(TaskIcon icon) => Glyphs.TryGetValue(icon, out var glyph) ? glyph : "🔘";

    public static IReadOnlyDictionary<TaskIcon, string> All => Glyphs;
}
