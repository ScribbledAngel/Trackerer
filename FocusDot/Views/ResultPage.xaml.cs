using FocusDot.Services;

namespace FocusDot.Views;

public partial class ResultPage : ContentPage
{
    readonly FocusProgress _progress;

    public ResultPage(FocusProgress progress, bool completed, int seconds)
    {
        InitializeComponent();
        _progress = progress;
        var next = FocusProgress.Format(progress.NextSeconds);

        if (completed)
        {
            TitleLabel.Text = "well done.";
            BodyLabel.Text = $"you stayed with the dot for {FocusProgress.Format(seconds)}. "
                + "every time you brought your focus back, you trained it.";
            NextLabel.Text = $"next session: {next}";
            AgainButton.Text = "go again";
        }
        else
        {
            TitleLabel.Text = "session ended.";
            BodyLabel.Text = "that's ok. noticing the pull to move is part of the practice too. "
                + "the dot will wait for you.";
            NextLabel.Text = $"next session stays at {next}";
            AgainButton.Text = "try again";
            Dot.Opacity = 0.35;
        }
    }

    async void OnDoneClicked(object? sender, EventArgs e) =>
        await Navigation.PopAsync(false);

    async void OnAgainClicked(object? sender, EventArgs e)
    {
        Navigation.InsertPageBefore(new ReadyPage(_progress), this);
        await Navigation.PopAsync(false);
    }
}
