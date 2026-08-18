using Trackerer.Drawing;

namespace Trackerer.Controls;

/// <summary>
/// A tiny freehand sketch pad for drawing a task's icon by hand. Captures touch points as
/// normalized (0..1) coordinates so the resulting drawing scales cleanly to any display size.
/// </summary>
public class IconDrawingPad : GraphicsView
{
    private readonly IconDrawable _drawable;
    private List<IconPoint>? _currentStroke;

    /// <summary>Raised after a stroke is finished (finger lifted) or the pad is cleared.</summary>
    public event EventHandler? StrokeChanged;

    public IconDrawingPad()
    {
        _drawable = new IconDrawable { StrokeColor = ResolveStrokeColor() };
        Drawable = _drawable;

        StartInteraction += OnStartInteraction;
        DragInteraction += OnDragInteraction;
        EndInteraction += OnEndInteraction;
    }

    public bool HasDrawing => _drawable.Strokes is { } s && !s.IsEmpty;

    public void LoadFromJson(string? json)
    {
        _drawable.Strokes = IconStrokes.FromJson(json) ?? new IconStrokes();
        Invalidate();
    }

    public string ToJson() => (_drawable.Strokes ?? new IconStrokes()).ToJson();

    public void Clear()
    {
        _drawable.Strokes = new IconStrokes();
        Invalidate();
        StrokeChanged?.Invoke(this, EventArgs.Empty);
    }

    private static Color ResolveStrokeColor()
    {
        if (Application.Current?.Resources.TryGetValue("Primary", out var resource) == true && resource is Color color)
        {
            return color;
        }
        return Colors.Gray;
    }

    private void OnStartInteraction(object? sender, TouchEventArgs e)
    {
        _drawable.Strokes ??= new IconStrokes();
        _currentStroke = new List<IconPoint>();
        _drawable.Strokes.Strokes.Add(_currentStroke);
        AddPoint(e);
        SetParentScrollDisallowed(true);
    }

    private void OnDragInteraction(object? sender, TouchEventArgs e) => AddPoint(e);

    private void OnEndInteraction(object? sender, TouchEventArgs e)
    {
        _currentStroke = null;
        SetParentScrollDisallowed(false);
        StrokeChanged?.Invoke(this, EventArgs.Empty);
    }

    private void AddPoint(TouchEventArgs e)
    {
        if (_currentStroke == null || Width <= 0 || Height <= 0) return;

        var touch = e.Touches.FirstOrDefault();
        _currentStroke.Add(new IconPoint
        {
            X = (float)(touch.X / Width),
            Y = (float)(touch.Y / Height)
        });
        Invalidate();
    }

    /// <summary>
    /// The editor page lives inside a ScrollView (lots of other fields to scroll to), and by
    /// default a drag on this pad gets stolen by that ScrollView instead of reaching us — the
    /// page scrolls where the user meant to draw. Telling the parent to stop intercepting touch
    /// for the duration of a stroke fixes it.
    ///
    /// This must NOT touch the native view's OnTouchListener directly (e.g. via the Android
    /// `View.Touch` event) — Android only allows one listener per view, and MAUI's own
    /// GraphicsView handler already owns it to drive StartInteraction/DragInteraction/
    /// EndInteraction. Attaching a second listener silently replaces MAUI's, breaking drawing
    /// entirely. Piggybacking on the interaction events we already get (which are themselves
    /// driven by that listener) avoids the conflict.
    /// </summary>
    private void SetParentScrollDisallowed(bool disallowed)
    {
#if ANDROID
        (Handler?.PlatformView as Android.Views.View)?.Parent?.RequestDisallowInterceptTouchEvent(disallowed);
#endif
    }
}
