using FocusDot.Services;

namespace FocusDot.Views;

/// <summary>The last thing seen before a session: how to practise, and the warning.</summary>
public partial class ReadyPage : ContentPage
{
    readonly FocusProgress _progress;

    public ReadyPage(FocusProgress progress)
    {
        InitializeComponent();
        _progress = progress;
        BeginButton.Text = $"begin · {FocusProgress.Format(progress.NextSeconds)}";
    }

    // Replace this page rather than stacking on it, so leaving a session never
    // lands back on the warning.
    async void OnBeginClicked(object? sender, EventArgs e)
    {
        Navigation.InsertPageBefore(new FocusPage(_progress, _progress.NextSeconds), this);
        await Navigation.PopAsync(false);
    }

    async void OnNotNowClicked(object? sender, EventArgs e) =>
        await Navigation.PopAsync(false);
}
