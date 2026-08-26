using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trackerer.Charting;
using Trackerer.Models;
using Trackerer.Services;

namespace Trackerer.ViewModels;

public partial class PRDetailViewModel : ObservableObject, IQueryAttributable
{
    private readonly IPRService _prService;
    private int _prTypeId;
    private List<PREntry> _allEntries = new();

    // Named CurrentPRType rather than PRType — a property can't share the exact name of its
    // own type (Trackerer.Models.PRType) without every unqualified reference in this class
    // ambiguously resolving to the type instead of the member.
    [ObservableProperty]
    private PRType? _currentPRType;

    [ObservableProperty]
    private string _newValueText = string.Empty;

    [ObservableProperty]
    private DateTime _newDate = DateTime.Today;

    [ObservableProperty]
    private string? _newNotes;

    [ObservableProperty]
    private ComparisonTagOption? _selectedTagOption;

    [ObservableProperty]
    private PRDifficulty? _selectedDifficulty;

    [ObservableProperty]
    private ComparisonMetricType? _selectedComparisonType;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _difficultySuggestionText;

    [ObservableProperty]
    private string _difficultySuggestionIcon = string.Empty;

    public bool HasDifficultySuggestion => !string.IsNullOrEmpty(DifficultySuggestionText);

    public ObservableCollection<ChartPoint> ChartPoints { get; } = new();
    public ObservableCollection<PREntryItemViewModel> Entries { get; } = new();
    public ObservableCollection<ComparisonTagOption> TagOptions { get; } = new();
    public ObservableCollection<ComparisonMetricType> AvailableComparisonTypes { get; } = new();
    public ObservableCollection<BarChartItem> ComparisonBars { get; } = new();

    public bool HasComparisonData => AvailableComparisonTypes.Count > 0;
    public string Unit => CurrentPRType?.Unit ?? string.Empty;

    public string BestValueText
    {
        get
        {
            if (_allEntries.Count == 0 || CurrentPRType == null) return "No entries yet";
            var best = CurrentPRType.LowerIsBetter
                ? _allEntries.OrderBy(e => e.Value).First()
                : _allEntries.OrderByDescending(e => e.Value).First();
            return $"{best.Value:0.##} {CurrentPRType.Unit} on {best.Date:MMM d, yyyy}";
        }
    }

    public PRDetailViewModel(IPRService prService)
    {
        _prService = prService;
    }

    partial void OnDifficultySuggestionTextChanged(string? value) => OnPropertyChanged(nameof(HasDifficultySuggestion));

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("prTypeId", out var prTypeId))
        {
            _prTypeId = int.Parse(prTypeId.ToString()!);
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
            CurrentPRType = await _prService.GetPRTypeByIdAsync(_prTypeId);
            if (CurrentPRType == null) return;

            _allEntries = await _prService.GetEntriesForTypeAsync(_prTypeId);

            ChartPoints.Clear();
            foreach (var e in _allEntries.OrderBy(e => e.Date))
            {
                ChartPoints.Add(new ChartPoint { Date = e.Date, Value = e.Value });
            }

            // Build the full "tag this entry" option list (every comparison metric value across
            // every configured type) plus a lookup so the entry list can show each one's label.
            var allTypes = await _prService.GetComparisonMetricTypesAsync();
            var tagNameByValueId = new Dictionary<int, string>();

            TagOptions.Clear();
            TagOptions.Add(new ComparisonTagOption(null, "No tag"));
            foreach (var type in allTypes)
            {
                var values = await _prService.GetComparisonMetricValuesAsync(type.Id);
                foreach (var value in values)
                {
                    var display = $"{type.Name}: {value.Name}";
                    TagOptions.Add(new ComparisonTagOption(value.Id, display));
                    tagNameByValueId[value.Id] = display;
                }
            }
            SelectedTagOption = TagOptions[0];

            Entries.Clear();
            foreach (var e in _allEntries.OrderByDescending(e => e.Date))
            {
                var tagText = e.ComparisonMetricValueId.HasValue && tagNameByValueId.TryGetValue(e.ComparisonMetricValueId.Value, out var name)
                    ? name
                    : null;
                Entries.Add(new PREntryItemViewModel(e, CurrentPRType.Unit, tagText));
            }

            // Only offer "compare by X" for comparison types that actually have tagged entries
            // for this PR type — no point showing an empty bar chart option.
            var taggedValueIds = _allEntries
                .Where(e => e.ComparisonMetricValueId.HasValue)
                .Select(e => e.ComparisonMetricValueId!.Value)
                .ToHashSet();

            AvailableComparisonTypes.Clear();
            if (taggedValueIds.Count > 0)
            {
                foreach (var type in allTypes)
                {
                    var values = await _prService.GetComparisonMetricValuesAsync(type.Id);
                    if (values.Any(v => taggedValueIds.Contains(v.Id)))
                    {
                        AvailableComparisonTypes.Add(type);
                    }
                }
            }
            OnPropertyChanged(nameof(HasComparisonData));

            SelectedComparisonType = AvailableComparisonTypes.FirstOrDefault();
            await RebuildComparisonBarsAsync();

            UpdateDifficultySuggestion();

            OnPropertyChanged(nameof(Unit));
            OnPropertyChanged(nameof(BestValueText));
        }
        finally
        {
            IsLoading = false;
        }
    }

    partial void OnSelectedComparisonTypeChanged(ComparisonMetricType? value)
    {
        _ = RebuildComparisonBarsAsync();
    }

    private async Task RebuildComparisonBarsAsync()
    {
        ComparisonBars.Clear();
        if (SelectedComparisonType == null) return;

        var values = await _prService.GetComparisonMetricValuesAsync(SelectedComparisonType.Id);
        foreach (var value in values)
        {
            var matching = _allEntries.Where(e => e.ComparisonMetricValueId == value.Id).ToList();
            if (matching.Count == 0) continue;
            ComparisonBars.Add(new BarChartItem { Label = value.Name, Value = matching.Average(e => e.Value) });
        }
    }

    [RelayCommand]
    private void SetDifficulty(PRDifficulty difficulty)
    {
        // Tapping the already-selected option clears it — logging a reaction is optional.
        SelectedDifficulty = SelectedDifficulty == difficulty ? null : difficulty;
    }

    [RelayCommand]
    private async Task LogEntryAsync()
    {
        if (CurrentPRType == null) return;

        if (!double.TryParse(NewValueText, out var value))
        {
            await Shell.Current.DisplayAlert("Error", "Please enter a valid number", "OK");
            return;
        }

        var entry = new PREntry
        {
            PRTypeId = CurrentPRType.Id,
            Value = value,
            Date = NewDate,
            Notes = string.IsNullOrWhiteSpace(NewNotes) ? null : NewNotes,
            ComparisonMetricValueId = SelectedTagOption?.ValueId,
            Difficulty = SelectedDifficulty
        };
        await _prService.LogEntryAsync(entry);

        NewValueText = string.Empty;
        NewNotes = null;
        NewDate = DateTime.Today;
        SelectedDifficulty = null;

        await LoadAsync();
    }

    /// <summary>
    /// Looks at the most recent "how did it feel?" reactions (most recent first) and suggests
    /// whether the difficulty should change:
    ///  - Easy (even once) → suggest increasing it, the record was too easy.
    ///  - Good, 3+ times in a row → suggest increasing; a single Good is just "on track".
    ///  - Hard → stay the same; 2+ Hard in a row → suggest decreasing.
    /// Only entries that actually have a reaction logged are considered — untagged entries
    /// don't break a streak, they're just skipped.
    /// </summary>
    private void UpdateDifficultySuggestion()
    {
        const int goodStreakToIncrease = 3;
        const int hardStreakToDecrease = 2;

        var reactions = _allEntries
            .Where(e => e.Difficulty.HasValue)
            .OrderByDescending(e => e.Date)
            .ThenByDescending(e => e.CreatedAt)
            .Select(e => e.Difficulty!.Value)
            .ToList();

        if (reactions.Count == 0)
        {
            DifficultySuggestionText = null;
            DifficultySuggestionIcon = string.Empty;
            return;
        }

        var latest = reactions[0];

        if (latest == PRDifficulty.Easy)
        {
            DifficultySuggestionText = "That felt easy — consider increasing the difficulty.";
            DifficultySuggestionIcon = "⬆️";
            return;
        }

        var streak = 1;
        for (var i = 1; i < reactions.Count && reactions[i] == latest; i++)
        {
            streak++;
        }

        if (latest == PRDifficulty.Good && streak >= goodStreakToIncrease)
        {
            DifficultySuggestionText = $"{streak} 'Good' reactions in a row — consider increasing the difficulty.";
            DifficultySuggestionIcon = "⬆️";
        }
        else if (latest == PRDifficulty.Hard && streak >= hardStreakToDecrease)
        {
            DifficultySuggestionText = $"{streak} 'Hard' reactions in a row — consider decreasing the difficulty.";
            DifficultySuggestionIcon = "⬇️";
        }
        else if (latest == PRDifficulty.Hard)
        {
            DifficultySuggestionText = "That felt hard — keep the difficulty the same for now.";
            DifficultySuggestionIcon = "➡️";
        }
        else
        {
            // A single Good (streak < 3) — on track, nothing to flag yet.
            DifficultySuggestionText = null;
            DifficultySuggestionIcon = string.Empty;
        }
    }

    [RelayCommand]
    private async Task DeleteEntryAsync(PREntryItemViewModel item)
    {
        var confirmed = await Shell.Current.DisplayAlert("Delete Entry", "Delete this logged entry?", "Delete", "Cancel");
        if (!confirmed) return;

        await _prService.DeleteEntryAsync(item.Entry.Id);
        await LoadAsync();
    }
}

/// <summary>One selectable option in the "tag this entry" picker — a specific comparison metric value, or "No tag".</summary>
public class ComparisonTagOption
{
    public int? ValueId { get; }
    public string Display { get; }

    public ComparisonTagOption(int? valueId, string display)
    {
        ValueId = valueId;
        Display = display;
    }

    public override string ToString() => Display;
}

/// <summary>One row in the PR detail page's entry history list.</summary>
public class PREntryItemViewModel
{
    public PREntry Entry { get; }
    public string ValueText { get; }
    public string DateText { get; }
    public string? TagText { get; }
    public bool HasTag => !string.IsNullOrEmpty(TagText);
    public bool HasNotes => !string.IsNullOrWhiteSpace(Entry.Notes);
    public string? DifficultyText { get; }
    public bool HasDifficulty => !string.IsNullOrEmpty(DifficultyText);

    public PREntryItemViewModel(PREntry entry, string unit, string? tagText)
    {
        Entry = entry;
        ValueText = $"{entry.Value:0.##} {unit}";
        DateText = entry.Date.ToString("MMM d, yyyy");
        TagText = tagText;
        DifficultyText = entry.Difficulty switch
        {
            PRDifficulty.Easy => "😅 Easy",
            PRDifficulty.Good => "👍 Good",
            PRDifficulty.Hard => "💪 Hard",
            _ => null
        };
    }
}
