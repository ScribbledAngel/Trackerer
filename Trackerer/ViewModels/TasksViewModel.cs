using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using Trackerer.Models;
using Trackerer.Services;
using Trackerer.Views;

namespace Trackerer.ViewModels;

public partial class TasksViewModel : ObservableObject
{
    private readonly IChallengeService _challengeService;
    private readonly ITaskService _taskService;
    private readonly IServiceProvider _serviceProvider;

    [ObservableProperty]
    private Challenge? _currentChallenge;

    [ObservableProperty]
    private ObservableCollection<TaskItemViewModel> _tasks = new();

    [ObservableProperty]
    private DateTime _selectedDate = DateTime.Today;

    [ObservableProperty]
    private bool _isLoading;

    public TasksViewModel(IChallengeService challengeService, ITaskService taskService, IServiceProvider serviceProvider)
    {
        _challengeService = challengeService;
        _taskService = taskService;
        _serviceProvider = serviceProvider;
    }

    [RelayCommand]
    private async Task LoadTasksAsync()
    {
        IsLoading = true;

        try
        {
            CurrentChallenge = await _challengeService.GetActiveChallengeAsync();

            if (CurrentChallenge != null)
            {
                // Reconcile "photo" tasks in case a photo was captured/selected for this day
                // through the Photos tab without the Tasks tab having been open at the time.
                await _taskService.SyncPhotoTaskCompletionsAsync(CurrentChallenge.Id, SelectedDate);

                var tasks = await _taskService.GetActiveTasksAsync(CurrentChallenge.Id);
                var completions = await _taskService.GetCompletionsForDateAsync(CurrentChallenge.Id, SelectedDate);

                Tasks.Clear();
                foreach (var task in tasks)
                {
                    var completion = completions.FirstOrDefault(c => c.TaskId == task.Id);
                    var isCompleted = completion?.Completed ?? false;
                    var repeatsCompleted = completion?.RepeatsCompleted ?? 0;
                    var quantityLogged = completion?.QuantityLogged ?? 0;
                    var quantityLogJson = completion?.QuantityLogJson;
                    Tasks.Add(new TaskItemViewModel(task, isCompleted, repeatsCompleted, quantityLogged, quantityLogJson, ToggleTaskCommand));
                }
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task ToggleTaskAsync(TaskItemViewModel taskItem)
    {
        if (CurrentChallenge == null) return;

        // Pomodoro/Quantity tasks route the same card-tap gesture to their own flow instead of
        // having a second, competing TapGestureRecognizer elsewhere on the card (nested gesture
        // recognizers on Android don't reliably pick the innermost one).
        if (taskItem.IsPomodoro)
        {
            await StartPomodoroAsync(taskItem);
            return;
        }

        if (taskItem.IsQuantity)
        {
            await AddQuantityAsync(taskItem);
            return;
        }

        await _taskService.ToggleTaskCompletionAsync(taskItem.Task.Id, SelectedDate);
        taskItem.IsCompleted = !taskItem.IsCompleted;
    }

    private async Task StartPomodoroAsync(TaskItemViewModel taskItem)
    {
        if (CurrentChallenge == null || !taskItem.IsPomodoro) return;
        if (taskItem.RepeatsCompleted >= taskItem.Task.PomodoroRepeats) return; // already fully done today

        var page = _serviceProvider.GetRequiredService<PomodoroSessionPage>();
        if (page.BindingContext is PomodoroSessionViewModel sessionViewModel)
        {
            sessionViewModel.Initialize(taskItem.Task, SelectedDate, taskItem.RepeatsCompleted);
        }

        await Shell.Current.Navigation.PushModalAsync(page);

        // The modal is gone by the time PushModalAsync's await resumes (the page pops itself),
        // so this is the right place to pick up whatever changed while it was on screen.
        await LoadTasksAsync();
    }

    private async Task AddQuantityAsync(TaskItemViewModel taskItem)
    {
        if (CurrentChallenge == null || !taskItem.IsQuantity) return;

        var remaining = Math.Max(0, taskItem.Task.QuantityTarget - taskItem.QuantityLogged);
        var promptMessage = remaining > 0
            ? $"How much {taskItem.Task.QuantityUnit} to add? ({remaining:0.##} {taskItem.Task.QuantityUnit} remaining)"
            : $"Already at target — add more {taskItem.Task.QuantityUnit} anyway?";

        var input = await Shell.Current.DisplayPromptAsync(
            taskItem.Task.Name,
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

        await _taskService.AddQuantityAsync(taskItem.Task.Id, SelectedDate, amount);
        await LoadTasksAsync();
    }

    [RelayCommand]
    private async Task RemoveQuantityEntryAsync(QuantityChipViewModel chip)
    {
        await _taskService.RemoveQuantityLogEntryAsync(chip.TaskId, SelectedDate, chip.Index);
        await LoadTasksAsync();
    }

    [RelayCommand]
    private async Task AddTaskAsync()
    {
        if (CurrentChallenge == null) return;
        await Shell.Current.GoToAsync($"taskeditor?challengeId={CurrentChallenge.Id}");
    }

    [RelayCommand]
    private async Task EditTaskAsync(TaskItemViewModel taskItem)
    {
        await Shell.Current.GoToAsync($"taskeditor?taskId={taskItem.Task.Id}");
    }

    [RelayCommand]
    private async Task ChangeDateAsync(int days)
    {
        SelectedDate = SelectedDate.AddDays(days);
        await LoadTasksAsync();
    }
}

public partial class TaskItemViewModel : ObservableObject
{
    public ChallengeTask Task { get; }

    [ObservableProperty]
    private bool _isCompleted;

    [ObservableProperty]
    private int _repeatsCompleted;

    [ObservableProperty]
    private double _quantityLogged;

    private readonly IRelayCommand<TaskItemViewModel> _toggleCommand;

    public TaskItemViewModel(
        ChallengeTask task,
        bool isCompleted,
        int repeatsCompleted,
        double quantityLogged,
        string? quantityLogJson,
        IRelayCommand<TaskItemViewModel> toggleCommand)
    {
        Task = task;
        IsCompleted = isCompleted;
        RepeatsCompleted = repeatsCompleted;
        QuantityLogged = quantityLogged;
        _toggleCommand = toggleCommand;

        if (IsPomodoro)
        {
            RebuildRepeatDots();
        }

        if (IsQuantity)
        {
            RebuildQuantityChips(quantityLogJson);
        }
    }

    public bool IsPomodoro => Task.TaskType == TaskType.Pomodoro;
    public bool IsQuantity => Task.TaskType == TaskType.Quantity;
    public bool IsStandard => !IsPomodoro && !IsQuantity;

    public ObservableCollection<PomodoroRepeatDotViewModel> RepeatDots { get; } = new();
    public ObservableCollection<QuantityChipViewModel> QuantityChips { get; } = new();

    public string QuantityProgressText => $"{QuantityLogged:0.##} / {Task.QuantityTarget:0.##} {Task.QuantityUnit}";

    partial void OnRepeatsCompletedChanged(int value) => RebuildRepeatDots();

    private void RebuildRepeatDots()
    {
        RepeatDots.Clear();
        for (var i = 1; i <= Task.PomodoroRepeats; i++)
        {
            RepeatDots.Add(new PomodoroRepeatDotViewModel(i <= RepeatsCompleted));
        }
    }

    private void RebuildQuantityChips(string? quantityLogJson)
    {
        QuantityChips.Clear();
        var log = QuantityLog.FromJson(quantityLogJson);
        for (var i = 0; i < log.Amounts.Count; i++)
        {
            QuantityChips.Add(new QuantityChipViewModel(Task.Id, i, log.Amounts[i], Task.QuantityUnit));
        }
    }

    public string XpText => $"{Task.XpReward} XP";
    public IRelayCommand<TaskItemViewModel> ToggleCommand => _toggleCommand;
}

/// <summary>One filled/unfilled dot in a Pomodoro task's repeat-progress row.</summary>
public class PomodoroRepeatDotViewModel
{
    public bool IsDone { get; }

    public PomodoroRepeatDotViewModel(bool isDone)
    {
        IsDone = isDone;
    }
}

/// <summary>One previously logged amount for a Quantity task, shown as a removable chip.</summary>
public class QuantityChipViewModel
{
    public int TaskId { get; }
    public int Index { get; }
    public double Amount { get; }
    public string DisplayText { get; }

    public QuantityChipViewModel(int taskId, int index, double amount, string unit)
    {
        TaskId = taskId;
        Index = index;
        Amount = amount;
        DisplayText = $"{amount:0.##} {unit}";
    }
}
