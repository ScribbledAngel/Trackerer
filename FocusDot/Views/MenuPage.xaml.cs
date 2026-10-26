using FocusDot.Services;

namespace FocusDot.Views;

public partial class MenuPage : ContentPage
{
    readonly FocusProgress _progress;

    public MenuPage(FocusProgress progress)
    {
        InitializeComponent();
        _progress = progress;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Refresh();
    }

    void Refresh()
    {
        NextLabel.Text = FocusProgress.Format(_progress.NextSeconds);

        var sessions = _progress.SessionsCompleted;
        if (sessions == 0)
        {
            StatsLabel.Text = "start small. each session you complete adds 3 seconds.";
            return;
        }

        var streak = _progress.DayStreak;
        StatsLabel.Text = $"{sessions} {(sessions == 1 ? "session" : "sessions")}"
            + $"  ·  {streak} {(streak == 1 ? "day" : "days")} in a row"
            + $"  ·  {FocusProgress.Format(_progress.TotalSeconds)} focused";
    }

    void OnShorterClicked(object? sender, EventArgs e)
    {
        _progress.NextSeconds -= FocusProgress.IncrementSeconds;
        Refresh();
    }

    void OnLongerClicked(object? sender, EventArgs e)
    {
        _progress.NextSeconds += FocusProgress.IncrementSeconds;
        Refresh();
    }

    async void OnNextTapped(object? sender, EventArgs e)
    {
        var entered = await DisplayPromptAsync(
            "next session",
            $"length in seconds ({FocusProgress.MinSeconds}–{FocusProgress.MaxSeconds})",
            accept: "set",
            cancel: "cancel",
            initialValue: _progress.NextSeconds.ToString(),
            maxLength: 4,
            keyboard: Keyboard.Numeric);

        if (int.TryParse(entered, out var seconds))
        {
            _progress.NextSeconds = seconds;
            Refresh();
        }
    }

    async void OnBeginClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new ReadyPage(_progress), false);

    async void OnGuideClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new GuidePage(), false);
}
