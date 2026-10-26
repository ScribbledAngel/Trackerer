using Trackerer.ViewModels;

namespace Trackerer.Views;

public partial class TimelapsePage : ContentPage
{
    public TimelapsePage(TimelapseViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
