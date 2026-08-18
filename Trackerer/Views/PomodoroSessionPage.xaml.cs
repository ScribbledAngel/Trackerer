using Trackerer.ViewModels;

namespace Trackerer.Views;

public partial class PomodoroSessionPage : ContentPage
{
    private readonly PomodoroSessionViewModel _viewModel;

    public PomodoroSessionPage(PomodoroSessionViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;

        _viewModel.CloseRequested += OnCloseRequested;
        _viewModel.KeepScreenOnChanged += OnKeepScreenOnChanged;
        _viewModel.LeaveDuringWorkRequested += OnLeaveDuringWorkRequested;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        // Apply whatever KeepScreenOn already defaulted to — the property-changed event only
        // fires on later toggles, not for the initial value set before the page was shown.
        SetKeepScreenOn(_viewModel.KeepScreenOn);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        // Always release the wake lock on the way out, regardless of how the switch was left —
        // this screen is the only reason it was ever held.
        SetKeepScreenOn(false);
    }

    /// <summary>
    /// Intercepts the hardware/gesture back button. During Work we can't let the default
    /// "just pop the modal" behavior happen silently — the user needs the same "you'll fail
    /// this repeat" warning as the in-page button gives.
    /// </summary>
    protected override bool OnBackButtonPressed()
    {
        if (_viewModel.IsWork)
        {
            _ = ConfirmAndFailAsync();
            return true; // swallow this back-press; ConfirmAndFailAsync decides what happens next
        }

        return base.OnBackButtonPressed();
    }

    private void OnLeaveDuringWorkRequested(object? sender, EventArgs e) => _ = ConfirmAndFailAsync();

    private async Task ConfirmAndFailAsync()
    {
        var leave = await DisplayAlert(
            "Leave now?",
            "If you leave now, this repeat will fail. Leave anyway?",
            "Leave (Fail)",
            "Stay");

        if (leave)
        {
            _viewModel.ConfirmLeaveDuringWork();
            await Navigation.PopModalAsync();
        }
    }

    private async void OnCloseRequested(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }

    private void OnKeepScreenOnChanged(object? sender, bool keepOn) => SetKeepScreenOn(keepOn);

    private void SetKeepScreenOn(bool keepOn)
    {
#if ANDROID
        var activity = Platform.CurrentActivity;
        if (activity?.Window == null) return;

        if (keepOn)
        {
            activity.Window.AddFlags(Android.Views.WindowManagerFlags.KeepScreenOn);
        }
        else
        {
            activity.Window.ClearFlags(Android.Views.WindowManagerFlags.KeepScreenOn);
        }
#endif
    }
}
