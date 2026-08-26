using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trackerer.Models;
using Trackerer.Services;

namespace Trackerer.ViewModels;

public partial class ComparisonMetricValuesViewModel : ObservableObject, IQueryAttributable
{
    private readonly IPRService _prService;
    private int _typeId;

    [ObservableProperty]
    private ComparisonMetricType? _parentType;

    [ObservableProperty]
    private ObservableCollection<ComparisonMetricValue> _values = new();

    [ObservableProperty]
    private string _newValueName = string.Empty;

    [ObservableProperty]
    private bool _isLoading;

    public ComparisonMetricValuesViewModel(IPRService prService)
    {
        _prService = prService;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("typeId", out var typeId))
        {
            _typeId = int.Parse(typeId.ToString()!);
            _ = LoadAsync().ContinueWith(t =>
            {
                System.Diagnostics.Debug.WriteLine(t.Exception);
            }, TaskContinuationOptions.OnlyOnFaulted);
        }
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var allTypes = await _prService.GetComparisonMetricTypesAsync();
            ParentType = allTypes.FirstOrDefault(t => t.Id == _typeId);

            var values = await _prService.GetComparisonMetricValuesAsync(_typeId);
            Values = new ObservableCollection<ComparisonMetricValue>(values);
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task AddValueAsync()
    {
        if (string.IsNullOrWhiteSpace(NewValueName))
        {
            await Shell.Current.DisplayAlert("Error", "Please enter an option name, e.g. 'Night Shift'", "OK");
            return;
        }

        await _prService.CreateComparisonMetricValueAsync(new ComparisonMetricValue
        {
            ComparisonMetricTypeId = _typeId,
            Name = NewValueName,
            SortOrder = Values.Count
        });
        NewValueName = string.Empty;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task RenameValueAsync(ComparisonMetricValue value)
    {
        var newName = await Shell.Current.DisplayPromptAsync("Rename", "Option name:", initialValue: value.Name);
        if (string.IsNullOrWhiteSpace(newName)) return;

        value.Name = newName;
        await _prService.UpdateComparisonMetricValueAsync(value);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task DeleteValueAsync(ComparisonMetricValue value)
    {
        var confirmed = await Shell.Current.DisplayAlert(
            "Delete Option",
            $"Delete '{value.Name}'? Any PR entries tagged with it will just lose that tag — their logged values stay.",
            "Delete", "Cancel");
        if (!confirmed) return;

        await _prService.DeleteComparisonMetricValueAsync(value.Id);
        Values.Remove(value);
    }
}
