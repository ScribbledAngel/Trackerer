using Microsoft.Maui.Graphics;

namespace Trackerer.Charting;

/// <summary>Draws a simple line-over-time chart: value on Y, date on X.</summary>
public class LineChartDrawable : IDrawable
{
    public List<ChartPoint> Points { get; set; } = new();
    public Color LineColor { get; set; } = Colors.Purple;
    public Color TextColor { get; set; } = Colors.Gray;
    public Color EmptyTextColor { get; set; } = Colors.Gray;
    public string Unit { get; set; } = string.Empty;

    private const float LeftPadding = 56;
    private const float RightPadding = 16;
    private const float TopPadding = 16;
    private const float BottomPadding = 32;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (Points.Count == 0)
        {
            canvas.FontColor = EmptyTextColor;
            canvas.FontSize = 14;
            canvas.DrawString("No entries logged yet", dirtyRect, HorizontalAlignment.Center, VerticalAlignment.Center);
            return;
        }

        var ordered = Points.OrderBy(p => p.Date).ToList();
        var minValue = ordered.Min(p => p.Value);
        var maxValue = ordered.Max(p => p.Value);
        if (Math.Abs(maxValue - minValue) < 0.0001)
        {
            // A flat/single-value series still needs headroom or everything draws on one line.
            minValue -= 1;
            maxValue += 1;
        }
        else
        {
            var pad = (maxValue - minValue) * 0.1;
            minValue -= pad;
            maxValue += pad;
        }

        var plotLeft = LeftPadding;
        var plotRight = dirtyRect.Width - RightPadding;
        var plotTop = TopPadding;
        var plotBottom = dirtyRect.Height - BottomPadding;
        var plotWidth = Math.Max(1, plotRight - plotLeft);
        var plotHeight = Math.Max(1, plotBottom - plotTop);

        var minDate = ordered.First().Date;
        var maxDate = ordered.Last().Date;
        var dateRangeDays = Math.Max(1, (maxDate - minDate).TotalDays);

        float XFor(DateTime d) => (float)(plotLeft + (d - minDate).TotalDays / dateRangeDays * plotWidth);
        float YFor(double v) => (float)(plotBottom - (v - minValue) / (maxValue - minValue) * plotHeight);

        // Axis lines
        canvas.StrokeColor = TextColor.WithAlpha(0.3f);
        canvas.StrokeSize = 1;
        canvas.DrawLine(plotLeft, plotTop, plotLeft, plotBottom);
        canvas.DrawLine(plotLeft, plotBottom, plotRight, plotBottom);

        // Min/max value labels
        canvas.FontColor = TextColor;
        canvas.FontSize = 11;
        canvas.DrawString($"{maxValue:0.##}{Unit}", 4, plotTop - 6, LeftPadding - 10, 16, HorizontalAlignment.Left, VerticalAlignment.Top);
        canvas.DrawString($"{minValue:0.##}{Unit}", 4, plotBottom - 8, LeftPadding - 10, 16, HorizontalAlignment.Left, VerticalAlignment.Top);

        // First/last date labels
        canvas.DrawString(minDate.ToString("MMM d"), plotLeft - 30, plotBottom + 8, 80, 16, HorizontalAlignment.Left, VerticalAlignment.Top);
        canvas.DrawString(maxDate.ToString("MMM d"), plotRight - 50, plotBottom + 8, 80, 16, HorizontalAlignment.Right, VerticalAlignment.Top);

        if (ordered.Count == 1)
        {
            var x = XFor(ordered[0].Date);
            var y = YFor(ordered[0].Value);
            canvas.FillColor = LineColor;
            canvas.FillCircle(x, y, 4);
            return;
        }

        // Line
        var path = new PathF();
        path.MoveTo(XFor(ordered[0].Date), YFor(ordered[0].Value));
        for (var i = 1; i < ordered.Count; i++)
        {
            path.LineTo(XFor(ordered[i].Date), YFor(ordered[i].Value));
        }
        canvas.StrokeColor = LineColor;
        canvas.StrokeSize = 3;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.DrawPath(path);

        // Dots
        canvas.FillColor = LineColor;
        foreach (var point in ordered)
        {
            canvas.FillCircle(XFor(point.Date), YFor(point.Value), 4);
        }
    }
}
