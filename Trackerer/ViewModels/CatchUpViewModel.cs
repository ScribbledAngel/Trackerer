using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trackerer.Models;
using Trackerer.Services;

namespace Trackerer.ViewModels;

/// <summary>
/// Shown instead of the Dashboard whenever a past day hasn't been finalized yet and still has
/// an incomplete required task — lets the user tick off (or untick) anything they actually did
/// that day before the challenge decides pass/fail for it. Ticking everything required here
/// counts exactly the same as having ticked it at the time.
/// </summary>
public partial class CatchUpViewModel : ObservableObject, IQueryAttributable
{
    private readonly IChallengeService _challengeService;
    private readonly ITaskService _taskService;
    private int _challengeId;
    private DateTime _date;

    [ObservableProperty]
    private string _dateText = string.Empty;

    [ObservableProperty]
    private ObservableCollection<CatchUpTaskItemViewModel> _tasks = new();

    [ObservableProperty]
    private bool _isLoading;

    public CatchUpViewModel(IChallengeService challengeService, ITaskService taskService)
    {
        _challengeService = challengeService;
        _taskService = taskService;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("date", out var value) &&
            DateTime.TryParseExact(value.ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            _date = parsed.Date;
            _ = LoadAsync();
        }
    }

    private async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var challenge = await _challengeService.GetActiveChallengeAsync();
            if (challenge == null) return;

            _challengeId = challenge.Id;
            DateText = _date.ToString("dddd, MMMM d");

            var tasks = await _taskService.GetActiveTasksAsync(_challengeId);
            var completions = await _taskService.GetCompletionsForDateAsync(_challengeId, _date);

            Tasks.Clear();
            foreach (var task in tasks)
            {
                var completion = completions.FirstOrDefault(c => c.TaskId == task.Id);
                var isCompleted = completion?.Completed ?? false;
                var quantityLogged = completion?.QuantityLogged ?? 0;
                Tasks.Add(new CatchUpTaskItemViewModel(task, isCompleted, quantityLogged, ToggleTaskCommand));
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task ToggleTaskAsync(CatchUpTaskItemViewModel item)
    {
        // Quantity/Pomodoro tasks aren't a plain yes/no — a bare toggle here would either mark
        // them done with no actual amount/repeats behind it, or (worse) flip an already-earned
        // completion back off despite the logged amount still meeting the target. Route them
        // through the same logic the Tasks tab uses instead.
        if (item.IsQuantity)
        {
            await AddQuantityAsync(item);
            return;
        }

        if (item.IsPomodoro)
        {
            // No redoing a live timer retroactively — a tap just confirms the repeats were
            // done. Forward-only (like MarkTaskCompleteAsync), since there's no sensible
            // "undo" for a completed Pomodoro here.
            await _taskService.MarkTaskCompleteAsync(item.Task.Id, _date);
            item.IsCompleted = true;
            return;
        }

        await _taskService.ToggleTaskCompletionAsync(item.Task.Id, _date);
        item.IsCompleted = !item.IsCompleted;
    }

    private async Task AddQuantityAsync(CatchUpTaskItemViewModel item)
    {
        var remaining = Math.Max(0, item.Task.QuantityTarget - item.QuantityLogged);
        var promptMessage = remaining > 0
            ? $"How much {item.Task.QuantityUnit} did you actually do on {_date:MMM d}? ({remaining:0.##} {item.Task.QuantityUnit} remaining)"
            : $"Already at target — add more {item.Task.QuantityUnit} anyway?";

        var input = await Shell.Current.DisplayPromptAsync(
            item.Task.Name,
            promptMessage,
            "Add", "Cancel",
            placeholder: "e.g. 0.5",
            keyboard: Keyboard.Numeric);

        if (string.IsNullOrWhiteSpace(input)) return;

        if (!double.TryParse(input, out var amount) || amount <= 0)
        {
            await Shell.Current.DisplayAlert("Error", "Please enter a number greater than 0", "OK");
            return;
        }

        var newTotal = await _taskService.AddQuantityAsync(item.Task.Id, _date, amount);
        item.QuantityLogged = newTotal;
        item.IsCompleted = newTotal >= item.Task.QuantityTarget;
    }

    [RelayCommand]
    private async Task ContinueAsync()
    {
        IsLoading = true;
        try
        {
            var wasReset = await _challengeService.FinalizeDayAsync(_challengeId, _date);
            if (wasReset)
            {
                await Shell.Current.DisplayAlert(
                    "Streak Reset",
                    $"Not all required tasks were completed for {_date:MMM d}, so that day didn't count and your streak has reset. You've got this!",
                    "OK");
            }

            await Shell.Current.GoToAsync("//challenges/dashboard");
        }
        finally
        {
            IsLoading = false;
        }
    }
}

/// <summary>One task row on the catch-up screen.</summary>
public partial class CatchUpTaskItemViewModel : ObservableObject
{
    public ChallengeTask Task { get; }

    [ObservableProperty]
    private bool _isCompleted;

    [ObservableProperty]
    private double _quantityLogged;

    public IRelayCommand<CatchUpTaskItemViewModel> ToggleCommand { get; }

    public CatchUpTaskItemViewModel(ChallengeTask task, bool isCompleted, double quantityLogged, IRelayCommand<CatchUpTaskItemViewModel> toggleCommand)
    {
        Task = task;
        IsCompleted = isCompleted;
        QuantityLogged = quantityLogged;
        ToggleCommand = toggleCommand;
    }

    public bool IsQuantity => Task.TaskType == TaskType.Quantity;
    public bool IsPomodoro => Task.TaskType == TaskType.Pomodoro;
    public bool IsStandard => !IsQuantity && !IsPomodoro;
    public bool ShowCheckbox => !IsQuantity;

    public string XpText => $"{Task.XpReward} XP";
    public string QuantityProgressText => $"{QuantityLogged:0.##} / {Task.QuantityTarget:0.##} {Task.QuantityUnit}";
}
