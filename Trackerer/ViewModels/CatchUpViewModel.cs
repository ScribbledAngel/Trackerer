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
                var isCompleted = completions.FirstOrDefault(c => c.TaskId == task.Id)?.Completed ?? false;
                Tasks.Add(new CatchUpTaskItemViewModel(task, isCompleted, ToggleTaskCommand));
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
        // A catch-up tick just marks the task done for that past date — same underlying call
        // the Tasks tab uses for "today", it just targets an earlier SelectedDate here.
        await _taskService.ToggleTaskCompletionAsync(item.Task.Id, _date);
        item.IsCompleted = !item.IsCompleted;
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

/// <summary>One task row on the catch-up screen — a plain checkbox regardless of task type
/// (Pomodoro/Quantity tasks are simply marked done or not here, no timer/quantity entry).</summary>
public partial class CatchUpTaskItemViewModel : ObservableObject
{
    public ChallengeTask Task { get; }

    [ObservableProperty]
    private bool _isCompleted;

    public IRelayCommand<CatchUpTaskItemViewModel> ToggleCommand { get; }

    public CatchUpTaskItemViewModel(ChallengeTask task, bool isCompleted, IRelayCommand<CatchUpTaskItemViewModel> toggleCommand)
    {
        Task = task;
        IsCompleted = isCompleted;
        ToggleCommand = toggleCommand;
    }

    public string XpText => $"{Task.XpReward} XP";
}
