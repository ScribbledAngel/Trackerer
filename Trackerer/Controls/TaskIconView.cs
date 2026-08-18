using Trackerer.Drawing;
using Trackerer.Models;

namespace Trackerer.Controls;

/// <summary>
/// Renders a task's icon regardless of which <see cref="IconKind"/> it uses — a preset emoji
/// glyph, free-typed custom text/emoji, or a small hand-drawn sketch. Used everywhere a task's
/// icon needs to show (task lists, the editor's live preview).
/// </summary>
public class TaskIconView : ContentView
{
    public static readonly BindableProperty IconKindProperty = BindableProperty.Create(
        nameof(IconKind), typeof(IconKind), typeof(TaskIconView), Models.IconKind.Preset, propertyChanged: OnAnyChanged);

    public static readonly BindableProperty PresetIconProperty = BindableProperty.Create(
        nameof(PresetIcon), typeof(TaskIcon), typeof(TaskIconView), TaskIcon.Default, propertyChanged: OnAnyChanged);

    public static readonly BindableProperty CustomTextProperty = BindableProperty.Create(
        nameof(CustomText), typeof(string), typeof(TaskIconView), null, propertyChanged: OnAnyChanged);

    public static readonly BindableProperty DrawingDataProperty = BindableProperty.Create(
        nameof(DrawingData), typeof(string), typeof(TaskIconView), null, propertyChanged: OnAnyChanged);

    public static readonly BindableProperty IconSizeProperty = BindableProperty.Create(
        nameof(IconSize), typeof(double), typeof(TaskIconView), 28.0, propertyChanged: OnAnyChanged);

    public IconKind IconKind
    {
        get => (IconKind)GetValue(IconKindProperty);
        set => SetValue(IconKindProperty, value);
    }

    public TaskIcon PresetIcon
    {
        get => (TaskIcon)GetValue(PresetIconProperty);
        set => SetValue(PresetIconProperty, value);
    }

    public string? CustomText
    {
        get => (string?)GetValue(CustomTextProperty);
        set => SetValue(CustomTextProperty, value);
    }

    public string? DrawingData
    {
        get => (string?)GetValue(DrawingDataProperty);
        set => SetValue(DrawingDataProperty, value);
    }

    public double IconSize
    {
        get => (double)GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    public TaskIconView()
    {
        Rebuild();
    }

    private static void OnAnyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ((TaskIconView)bindable).Rebuild();
    }

    private void Rebuild()
    {
        WidthRequest = IconSize;
        HeightRequest = IconSize;

        if (IconKind == Models.IconKind.Drawing)
        {
            var strokes = IconStrokes.FromJson(DrawingData);
            if (strokes != null && !strokes.IsEmpty)
            {
                Content = new GraphicsView
                {
                    Drawable = new IconDrawable { Strokes = strokes, StrokeColor = ResolveStrokeColor() },
                    WidthRequest = IconSize,
                    HeightRequest = IconSize,
                    InputTransparent = true
                };
                return;
            }
            // No strokes saved yet (or corrupt data) — fall through to a default glyph below
            // rather than showing a blank icon.
        }

        var text = IconKind == Models.IconKind.Custom && !string.IsNullOrWhiteSpace(CustomText)
            ? CustomText
            : TaskIconGlyphs.GetGlyph(PresetIcon);

        Content = new Label
        {
            Text = text,
            FontSize = IconSize * 0.75,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };
    }

    private static Color ResolveStrokeColor()
    {
        if (Application.Current?.Resources.TryGetValue("Primary", out var resource) == true && resource is Color color)
        {
            return color;
        }
        return Colors.Gray;
    }
}
