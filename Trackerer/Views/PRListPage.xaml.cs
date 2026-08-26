using Trackerer.ViewModels;

namespace Trackerer.Views;

public partial class PRListPage : ContentPage
{
    private readonly PRListViewModel _viewModel;

    public PRListPage(PRListViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            await _viewModel.LoadPRTypesCommand.ExecuteAsync(null);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading PR types: {ex}");
        }
    }
}
