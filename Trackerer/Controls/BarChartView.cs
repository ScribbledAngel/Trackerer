using System.Collections;
using Trackerer.Charting;

namespace Trackerer.Controls;

/// <summary>Bindable GraphicsView wrapper around <see cref="BarChartDrawable"/>.</summary>
public class BarChartView : GraphicsView
{
    public static readonly BindableProperty BarsProperty = BindableProperty.Create(
        nameof(Bars), typeof(IEnumerable), typeof(BarChartView), null, propertyChanged: OnAnyChanged);

    public static readonly BindableProperty UnitProperty = BindableProperty.Create(
        nameof(Unit), typeof(string), typeof(BarChartView), string.Empty, propertyChanged: OnAnyChanged);

    private readonly BarChartDrawable _drawable = new();

    public IEnumerable? Bars
    {
        get => (IEnumerable?)GetValue(BarsProperty);
        set => SetValue(BarsProperty, value);
    }

    public string Unit
    {
        get => (string)GetValue(UnitProperty);
        set => SetValue(UnitProperty, value);
    }

    public BarChartView()
    {
        Drawable = _drawable;
        _drawable.BarColor = ResolveColor("Primary", Colors.Purple);
        _drawable.TextColor = Colors.Gray;
    }

    private static void OnAnyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (BarChartView)bindable;
        view._drawable.Bars = view.Bars?.Cast<BarChartItem>().ToList() ?? new List<BarChartItem>();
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
