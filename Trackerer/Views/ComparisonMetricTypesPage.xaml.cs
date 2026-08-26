using Trackerer.ViewModels;

namespace Trackerer.Views;

public partial class ComparisonMetricTypesPage : ContentPage
{
    private readonly ComparisonMetricTypesViewModel _viewModel;

    public ComparisonMetricTypesPage(ComparisonMetricTypesViewModel viewModel)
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
            await _viewModel.LoadTypesCommand.ExecuteAsync(null);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading comparison metrics: {ex}");
        }
    }
}
