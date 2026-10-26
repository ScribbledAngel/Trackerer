namespace FocusDot.Views;

public partial class GuidePage : ContentPage
{
    public GuidePage()
    {
        InitializeComponent();
    }

    async void OnBackClicked(object? sender, EventArgs e) =>
        await Navigation.PopAsync(false);
}
