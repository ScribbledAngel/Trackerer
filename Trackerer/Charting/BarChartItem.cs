namespace Trackerer.Charting;

/// <summary>One labeled bar on a comparison chart, e.g. an average value grouped by a tag.</summary>
public class BarChartItem
{
    public string Label { get; set; } = string.Empty;
    public double Value { get; set; }
}
