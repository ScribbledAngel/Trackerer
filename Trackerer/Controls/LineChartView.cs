using System.Collections;
using Trackerer.Charting;

namespace Trackerer.Controls;

/// <summary>Bindable GraphicsView wrapper around <see cref="LineChartDrawable"/>.</summary>
public class LineChartView : GraphicsView
{
    public static readonly BindableProperty PointsProperty = BindableProperty.Create(
        nameof(Points), typeof(IEnumerable), typeof(LineChartView), null, propertyChanged: OnAnyChanged);

    public static readonly BindableProperty UnitProperty = BindableProperty.Create(
        nameof(Unit), typeof(string), typeof(LineChartView), string.Empty, propertyChanged: OnAnyChanged);

    private readonly LineChartDrawable _drawable = new();

    public IEnumerable? Points
    {
        get => (IEnumerable?)GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    public string Unit
    {
        get => (string)GetValue(UnitProperty);
        set => SetValue(UnitProperty, value);
    }

    public LineChartView()
    {
        Drawable = _drawable;
        _drawable.LineColor = ResolveColor("Primary", Colors.Purple);
        _drawable.TextColor = Colors.Gray;
    }

    private static void OnAnyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (LineChartView)bindable;
        view._drawable.Points = view.Points?.Cast<ChartPoint>().ToList() ?? new List<ChartPoint>();
        view._drawable.Unit = view.Unit;
        view.Invalidate();
    }

    private static Color ResolveColor(string key, Color fallback)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var resource) == true && resource is Color color)
        {
            return color;
        }
        return fallback;
    }
}
