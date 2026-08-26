using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trackerer.Models;
using Trackerer.Services;

namespace Trackerer.ViewModels;

public partial class PRListViewModel : ObservableObject
{
    private readonly IPRService _prService;

    // Named "Types" rather than "PRTypes" — CommunityToolkit's [ObservableProperty] generator
    // only capitalizes the single letter after the underscore (_prTypes -> PrTypes, not
    // PRTypes), which would silently mismatch every "PRTypes" reference elsewhere.
    [ObservableProperty]
    private ObservableCollection<PRListItemViewModel> _types = new();

    [ObservableProperty]
    private bool _isLoading;

    public PRListViewModel(IPRService prService)
    {
        _prService = prService;
    }

    [RelayCommand]
    private async Task LoadPRTypesAsync()
    {
        IsLoading = true;
        try
        {
            var types = await _prService.GetPRTypesAsync();
            var items = new List<PRListItemViewModel>();

            foreach (var type in types)
            {
                var best = await _prService.GetBestEntryAsync(type.Id);
                items.Add(new PRListItemViewModel(type, best));
            }

            Types = new ObservableCollection<PRListItemViewModel>(items);
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task AddPRTypeAsync()
    {
        await Shell.Current.GoToAsync("prtypeeditor");
    }

    [RelayCommand]
    private async Task OpenDetailAsync(PRListItemViewModel item)
    {
        await Shell.Current.GoToAsync($"prdetail?prTypeId={item.Type.Id}");
    }

    [RelayCommand]
    private async Task EditPRTypeAsync(PRListItemViewModel item)
    {
        await Shell.Current.GoToAsync($"prtypeeditor?prTypeId={item.Type.Id}");
    }

    [RelayCommand]
    private async Task DeletePRTypeAsync(PRListItemViewModel item)
    {
        var confirmed = await Shell.Current.DisplayAlert(
            "Delete PR Type",
            $"Delete '{item.Type.Name}' and every entry logged for it? This can't be undone.",
            "Delete", "Cancel");
        if (!confirmed) return;

        await _prService.DeletePRTypeAsync(item.Type.Id);
        Types.Remove(item);
    }

    [RelayCommand]
    private async Task GoHomeAsync()
    {
        await Shell.Current.GoToAsync("//home");
    }
}

/// <summary>One row in the PR list: a PR type plus its current best value, if any.</summary>
public class PRListItemViewModel
{
    public PRType Type { get; }
    public PREntry? BestEntry { get; }

    public PRListItemViewModel(PRType type, PREntry? bestEntry)
    {
        Type = type;
        BestEntry = bestEntry;
    }

    public string BestValueText => BestEntry == null
        ? "No entries yet"
        : $"Best: {BestEntry.Value:0.##} {Type.Unit} ({BestEntry.Date:MMM d, yyyy})";

    public string MetricSummary => $"{Type.MetricType} · {(Type.LowerIsBetter ? "Lower is better" : "Higher is better")}";
}
