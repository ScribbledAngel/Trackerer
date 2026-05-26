using Trackerer.ViewModels;

namespace Trackerer.Views;

public partial class PhotosPage : ContentPage
{
    public PhotosPage(PhotosViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is PhotosViewModel vm)
        {
            await vm.LoadPhotosCommand.ExecuteAsync(null);
        }
    }
}
