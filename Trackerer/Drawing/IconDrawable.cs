using Microsoft.Maui.Graphics;

namespace Trackerer.Drawing;

/// <summary>Renders a set of <see cref="IconStrokes"/>, scaled to whatever size it's drawn at.</summary>
public class IconDrawable : IDrawable
{
    public IconStrokes? Strokes { get; set; }
    public Color StrokeColor { get; set; } = Colors.Black;
    public float LineWidth { get; set; } = 4f;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (Strokes == null || Strokes.Strokes.Count == 0) return;

        canvas.StrokeColor = StrokeColor;
        canvas.StrokeSize = LineWidth;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeLineJoin = LineJoin.Round;

        foreach (var stroke in Strokes.Strokes)
        {
            if (stroke.Count < 2) continue;

            var path = new PathF();
            path.MoveTo(stroke[0].X * dirtyRect.Width, stroke[0].Y * dirtyRect.Height);
            for (var i = 1; i < stroke.Count; i++)
            {
                path.LineTo(stroke[i].X * dirtyRect.Width, stroke[i].Y * dirtyRect.Height);
            }
            canvas.DrawPath(path);
        }
    }
}
