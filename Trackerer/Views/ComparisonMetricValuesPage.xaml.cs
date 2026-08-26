using Trackerer.ViewModels;

namespace Trackerer.Views;

public partial class ComparisonMetricValuesPage : ContentPage
{
    public ComparisonMetricValuesPage(ComparisonMetricValuesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
