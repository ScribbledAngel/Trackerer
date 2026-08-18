using System.Text.Json;

namespace Trackerer.Drawing;

/// <summary>One point of a stroke, normalized to 0..1 so the drawing scales to any canvas size.</summary>
public class IconPoint
{
    public float X { get; set; }
    public float Y { get; set; }
}

/// <summary>A hand-drawn task icon: a set of freehand strokes, each a list of normalized points.</summary>
public class IconStrokes
{
    public List<List<IconPoint>> Strokes { get; set; } = new();

    public bool IsEmpty => Strokes.Count == 0 || Strokes.All(s => s.Count < 2);

    public string ToJson() => JsonSerializer.Serialize(this);

    public static IconStrokes? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            return JsonSerializer.Deserialize<IconStrokes>(json);
        }
        catch
        {
            // Corrupt/old data shouldn't crash the app — just render as if there's no drawing.
            return null;
        }
    }
}
