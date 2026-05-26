using Trackerer.ViewModels;

namespace Trackerer.Views;

public partial class TasksPage : ContentPage
{
    public TasksPage(TasksViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is TasksViewModel vm)
        {
            try
            {
                await vm.LoadTasksCommand.ExecuteAsync(null);
            }
            catch (Exception ex)
            {
                // TODO: Log the exception or show an error message to the user
                System.Diagnostics.Debug.WriteLine($"Error loading tasks: {ex}");
            }
        }
    }
}
