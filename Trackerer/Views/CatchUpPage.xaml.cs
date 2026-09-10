using Trackerer.ViewModels;

namespace Trackerer.Views;

public partial class CatchUpPage : ContentPage
{
    public CatchUpPage(CatchUpViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
