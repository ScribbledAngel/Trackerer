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
                    Tasks.Add(new TaskItemViewModel(task, isCompleted, repeatsCompleted, ToggleTaskCommand));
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

        // Pomodoro tasks only complete via the live session — route the same card-tap gesture
        // there instead of having a second, competing TapGestureRecognizer on the repeat-dots
        // row (nested gesture recognizers on Android don't reliably pick the innermost one).
        if (taskItem.IsPomodoro)
        {
            await StartPomodoroAsync(taskItem);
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

    private readonly IRelayCommand<TaskItemViewModel> _toggleCommand;

    public TaskItemViewModel(ChallengeTask task, bool isCompleted, int repeatsCompleted, IRelayCommand<TaskItemViewModel> toggleCommand)
    {
        Task = task;
        IsCompleted = isCompleted;
        RepeatsCompleted = repeatsCompleted;
        _toggleCommand = toggleCommand;

        if (IsPomodoro)
        {
            RebuildRepeatDots();
        }
    }

    public bool IsPomodoro => Task.TaskType == TaskType.Pomodoro;
    public bool IsStandard => !IsPomodoro;

    public ObservableCollection<PomodoroRepeatDotViewModel> RepeatDots { get; } = new();

    partial void OnRepeatsCompletedChanged(int value) => RebuildRepeatDots();

    private void RebuildRepeatDots()
    {
        RepeatDots.Clear();
        for (var i = 1; i <= Task.PomodoroRepeats; i++)
        {
            RepeatDots.Add(new PomodoroRepeatDotViewModel(i <= RepeatsCompleted));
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
