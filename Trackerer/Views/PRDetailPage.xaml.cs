using Trackerer.ViewModels;

namespace Trackerer.Views;

public partial class PRDetailPage : ContentPage
{
    public PRDetailPage(PRDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
