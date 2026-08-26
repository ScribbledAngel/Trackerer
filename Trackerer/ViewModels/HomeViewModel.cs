using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Trackerer.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    [RelayCommand]
    private async Task GoToChallengesAsync()
    {
        await Shell.Current.GoToAsync("//challenges/dashboard");
    }

    [RelayCommand]
    private async Task GoToPRTrackerAsync()
    {
        await Shell.Current.GoToAsync("//prtracker/prlist");
    }
}
