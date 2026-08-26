using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trackerer.Models;
using Trackerer.Services;

namespace Trackerer.ViewModels;

public partial class PRTypeEditorViewModel : ObservableObject, IQueryAttributable
{
    private readonly IPRService _prService;
    private int? _prTypeId;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private PRMetricType _metricType = PRMetricType.Weight;

    [ObservableProperty]
    private string _unit = string.Empty;

    [ObservableProperty]
    private bool _lowerIsBetter;

    [ObservableProperty]
    private string? _notes;

    [ObservableProperty]
    private bool _isEditMode;

    [ObservableProperty]
    private string _title = "Add PR Type";

    public PRTypeEditorViewModel(IPRService prService)
    {
        _prService = prService;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("prTypeId", out var prTypeId))
        {
            _prTypeId = int.Parse(prTypeId.ToString()!);
            IsEditMode = true;
            Title = "Edit PR Type";
            _ = LoadPRTypeAsync().ContinueWith(t =>
            {
                System.Diagnostics.Debug.WriteLine(t.Exception);
            }, TaskContinuationOptions.OnlyOnFaulted);
        }
        else
        {
            IsEditMode = false;
            Title = "Add PR Type";
        }
    }

    private async Task LoadPRTypeAsync()
    {
        if (!_prTypeId.HasValue) return;

        var type = await _prService.GetPRTypeByIdAsync(_prTypeId.Value);
        if (type == null) return;

        Name = type.Name;
        MetricType = type.MetricType;
        Unit = type.Unit;
        LowerIsBetter = type.LowerIsBetter;
        Notes = type.Notes;
    }

    [RelayCommand]
    private void SetMetricType(PRMetricType type)
    {
        MetricType = type;

        // Nudge the unit field with a sensible default when it's still empty, without
        // clobbering something the user already typed.
        if (string.IsNullOrWhiteSpace(Unit))
        {
            Unit = type switch
            {
                PRMetricType.Weight => "kg",
                PRMetricType.Time => "sec",
                PRMetricType.Distance => "km",
                _ => ""
            };
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            await Shell.Current.DisplayAlert("Error", "Please enter a name", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(Unit))
        {
            await Shell.Current.DisplayAlert("Error", "Please enter a unit (e.g. kg, sec, km, reps)", "OK");
            return;
        }

        if (IsEditMode && _prTypeId.HasValue)
        {
            var type = await _prService.GetPRTypeByIdAsync(_prTypeId.Value);
            if (type != null)
            {
                type.Name = Name;
                type.MetricType = MetricType;
                type.Unit = Unit;
                type.LowerIsBetter = LowerIsBetter;
                type.Notes = Notes;
                await _prService.UpdatePRTypeAsync(type);
            }
        }
        else
        {
            var newType = new PRType
            {
                Name = Name,
                MetricType = MetricType,
                Unit = Unit,
                LowerIsBetter = LowerIsBetter,
                Notes = Notes
            };
            await _prService.CreatePRTypeAsync(newType);
        }

        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private async Task CancelAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}
