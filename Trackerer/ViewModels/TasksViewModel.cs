using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using Trackerer.Models;
using Trackerer.Services;

namespace Trackerer.ViewModels;

public partial class TasksViewModel : ObservableObject
{
    private readonly IChallengeService _challengeService;
    private readonly ITaskService _taskService;

    [ObservableProperty]
    private Challenge? _currentChallenge;

    [ObservableProperty]
    private ObservableCollection<TaskItemViewModel> _tasks = new();

    [ObservableProperty]
    private DateTime _selectedDate = DateTime.Today;

    [ObservableProperty]
    private bool _isLoading;

    public TasksViewModel(IChallengeService challengeService, ITaskService taskService)
    {
        _challengeService = challengeService;
        _taskService = taskService;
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
                    var isCompleted = completions.Any(c => c.TaskId == task.Id && c.Completed);
                    Tasks.Add(new TaskItemViewModel(task, isCompleted, ToggleTaskCommand));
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

        await _taskService.ToggleTaskCompletionAsync(taskItem.Task.Id, SelectedDate);
        taskItem.IsCompleted = !taskItem.IsCompleted;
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

    private readonly IRelayCommand<TaskItemViewModel> _toggleCommand;

    public TaskItemViewModel(ChallengeTask task, bool isCompleted, IRelayCommand<TaskItemViewModel> toggleCommand)
    {
        Task = task;
        IsCompleted = isCompleted;
        _toggleCommand = toggleCommand;
    }

    public string XpText => $"{Task.XpReward} XP";
    public IRelayCommand<TaskItemViewModel> ToggleCommand => _toggleCommand;
}
