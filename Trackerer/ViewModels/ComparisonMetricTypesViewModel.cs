using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trackerer.Models;
using Trackerer.Services;

namespace Trackerer.ViewModels;

public partial class ComparisonMetricTypesViewModel : ObservableObject
{
    private readonly IPRService _prService;

    [ObservableProperty]
    private ObservableCollection<ComparisonMetricType> _types = new();

    [ObservableProperty]
    private string _newTypeName = string.Empty;

    [ObservableProperty]
    private bool _isLoading;

    public ComparisonMetricTypesViewModel(IPRService prService)
    {
        _prService = prService;
    }

    [RelayCommand]
    private async Task LoadTypesAsync()
    {
        IsLoading = true;
        try
        {
            var types = await _prService.GetComparisonMetricTypesAsync();
            Types = new ObservableCollection<ComparisonMetricType>(types);
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task AddTypeAsync()
    {
        if (string.IsNullOrWhiteSpace(NewTypeName))
        {
            await Shell.Current.DisplayAlert("Error", "Please enter a name, e.g. 'Menstrual Phase' or 'Shift Type'", "OK");
            return;
        }

        await _prService.CreateComparisonMetricTypeAsync(new ComparisonMetricType { Name = NewTypeName });
        NewTypeName = string.Empty;
        await LoadTypesAsync();
    }

    [RelayCommand]
    private async Task RenameTypeAsync(ComparisonMetricType type)
    {
        var newName = await Shell.Current.DisplayPromptAsync("Rename", "Comparison metric name:", initialValue: type.Name);
        if (string.IsNullOrWhiteSpace(newName)) return;

        type.Name = newName;
        await _prService.UpdateComparisonMetricTypeAsync(type);
        await LoadTypesAsync();
    }

    [RelayCommand]
    private async Task DeleteTypeAsync(ComparisonMetricType type)
    {
        var confirmed = await Shell.Current.DisplayAlert(
            "Delete Comparison Metric",
            $"Delete '{type.Name}' and its options? Any PR entries tagged with it will just lose that tag — their logged values stay.",
            "Delete", "Cancel");
        if (!confirmed) return;

        await _prService.DeleteComparisonMetricTypeAsync(type.Id);
        Types.Remove(type);
    }

    [RelayCommand]
    private async Task OpenValuesAsync(ComparisonMetricType type)
    {
        await Shell.Current.GoToAsync($"comparisonvalues?typeId={type.Id}");
    }

    [RelayCommand]
    private async Task GoHomeAsync()
    {
        await Shell.Current.GoToAsync("//home");
    }
}
