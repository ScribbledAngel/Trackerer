using Microsoft.Maui.Graphics;

namespace Trackerer.Charting;

/// <summary>Draws a simple grouped bar chart, e.g. average PR value per comparison-metric tag.</summary>
public class BarChartDrawable : IDrawable
{
    public List<BarChartItem> Bars { get; set; } = new();
    public Color BarColor { get; set; } = Colors.Purple;
    public Color TextColor { get; set; } = Colors.Gray;
    public string Unit { get; set; } = string.Empty;

    private const float TopPadding = 24;
    private const float BottomPadding = 40;
    private const float SidePadding = 12;
    private const float BarGap = 16;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (Bars.Count == 0)
        {
            canvas.FontColor = TextColor;
            canvas.FontSize = 14;
            canvas.DrawString("No tagged entries yet", dirtyRect, HorizontalAlignment.Center, VerticalAlignment.Center);
            return;
        }

        var maxValue = Bars.Max(b => b.Value);
        if (maxValue <= 0) maxValue = 1;

        var plotTop = TopPadding;
        var plotBottom = dirtyRect.Height - BottomPadding;
        var plotHeight = Math.Max(1, plotBottom - plotTop);
        var plotLeft = SidePadding;
        var plotRight = dirtyRect.Width - SidePadding;
        var totalWidth = Math.Max(1, plotRight - plotLeft);

        var barWidth = (totalWidth - BarGap * (Bars.Count - 1)) / Bars.Count;
        if (barWidth < 8) barWidth = 8;

        canvas.StrokeColor = TextColor.WithAlpha(0.3f);
        canvas.StrokeSize = 1;
        canvas.DrawLine(plotLeft, plotBottom, plotRight, plotBottom);

        var x = plotLeft;
        foreach (var bar in Bars)
        {
            var barHeight = (float)(bar.Value / maxValue * plotHeight);
            var top = plotBottom - barHeight;

            canvas.FillColor = BarColor;
            canvas.FillRoundedRectangle(x, top, (float)barWidth, barHeight, 6);

            canvas.FontColor = TextColor;
            canvas.FontSize = 11;
            canvas.DrawString($"{bar.Value:0.##}{Unit}", x - 10, top - 20, (float)barWidth + 20, 16, HorizontalAlignment.Center, VerticalAlignment.Bottom);
            canvas.DrawString(bar.Label, x - 10, plotBottom + 6, (float)barWidth + 20, 32, HorizontalAlignment.Center, VerticalAlignment.Top);

            x += (float)barWidth + BarGap;
        }
    }
}
