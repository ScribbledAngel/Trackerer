using Trackerer.ViewModels;

namespace Trackerer.Views;

public partial class PRTypeEditorPage : ContentPage
{
    public PRTypeEditorPage(PRTypeEditorViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
