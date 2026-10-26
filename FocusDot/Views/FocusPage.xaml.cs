using FocusDot.Services;

namespace FocusDot.Views;

/// <summary>
/// The session itself. Nothing but the dot; no timer. Tapping, pressing back or
/// leaving the app fails the session; letting it run out completes it.
/// </summary>
public partial class FocusPage : ContentPage
{
    readonly FocusProgress _progress;
    readonly int _seconds;
    readonly CancellationTokenSource _cts = new();
    Window? _window;
    bool _started;
    bool _ended;
    bool _failedWhileAway;

    public FocusPage(FocusProgress progress, int seconds)
    {
        InitializeComponent();
        _progress = progress;
        _seconds = seconds;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_started)
            return;
        _started = true;

        ScreenChrome.EnterFocus();
        _window = Window;
        if (_window is not null)
        {
            _window.Deactivated += OnLeftApp;
            _window.Stopped += OnLeftApp;
            _window.Activated += OnReturnedToApp;
        }

        try
        {
            await Task.Delay(TimeSpan.FromSeconds(_seconds), _cts.Token);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        await CompleteAsync();
    }

    protected override bool OnBackButtonPressed()
    {
        Fail();
        return true;
    }

    void OnTouched(object? sender, EventArgs e) => Fail();

    // Navigating while the activity is paused or stopped is unsafe on Android, so
    // leaving the app only marks the session failed; the result shows on return.
    void OnLeftApp(object? sender, EventArgs e)
    {
        if (_ended)
            return;
        _ended = true;
        _failedWhileAway = true;
        _cts.Cancel();
    }

    async void OnReturnedToApp(object? sender, EventArgs e)
    {
        if (!_failedWhileAway)
            return;
        _failedWhileAway = false;
        await ShowResultAsync(completed: false);
    }

    async void Fail()
    {
        if (_ended)
            return;
        _ended = true;
        _cts.Cancel();
        await ShowResultAsync(completed: false);
    }

    async Task CompleteAsync()
    {
        if (_ended)
            return;
        _ended = true;

        _progress.RecordCompleted(_seconds);
        SessionBuzz.Play();

        await Dot.FadeToAsync(0, 900, Easing.CubicIn);
        await ShowResultAsync(completed: true);
    }

    async Task ShowResultAsync(bool completed)
    {
        if (_window is not null)
        {
            _window.Deactivated -= OnLeftApp;
            _window.Stopped -= OnLeftApp;
            _window.Activated -= OnReturnedToApp;
        }
        ScreenChrome.ExitFocus();

        Navigation.InsertPageBefore(new ResultPage(_progress, completed, _seconds), this);
        await Navigation.PopAsync(false);
    }
}
