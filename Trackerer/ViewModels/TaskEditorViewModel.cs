using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trackerer.Models;
using Trackerer.Services;

namespace Trackerer.ViewModels;

public partial class TaskEditorViewModel : ObservableObject, IQueryAttributable
{
    private readonly ITaskService _taskService;
    private int? _taskId;
    private int? _challengeId;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private TaskIcon _selectedIcon = TaskIcon.Default;

    [ObservableProperty]
    private int _xpReward = 10;

    [ObservableProperty]
    private bool _isRequired;

    [ObservableProperty]
    private bool _isEditMode;

    [ObservableProperty]
    private string _title = "Add Task";

    public List<TaskIcon> AvailableIcons { get; } = Enum.GetValues<TaskIcon>().ToList();

    public TaskEditorViewModel(ITaskService taskService)
    {
        _taskService = taskService;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("taskId", out var taskId))
        {
            _taskId = int.Parse(taskId.ToString()!);
            IsEditMode = true;
            Title = "Edit Task";
            _ = LoadTaskAsync().ContinueWith(t =>
            {
                // Log or handle exceptions here
                System.Diagnostics.Debug.WriteLine(t.Exception);
            }, TaskContinuationOptions.OnlyOnFaulted);
        }
        else if (query.TryGetValue("challengeId", out var challengeId))
        {
            _challengeId = int.Parse(challengeId.ToString()!);
            IsEditMode = false;
            Title = "Add Task";
        }
    }

    private async Task LoadTaskAsync()
    {
        if (_taskId.HasValue)
        {
            var task = await _taskService.GetTaskByIdAsync(_taskId.Value);
            if (task != null)
            {
                _challengeId = task.ChallengeId;
                Name = task.Name;
                SelectedIcon = task.Icon;
                XpReward = task.XpReward;
                IsRequired = task.IsRequired;
            }
        }
    }

    [RelayCommand]
    private async Task SaveTaskAsync()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            await Shell.Current.DisplayAlert("Error", "Please enter a task name", "OK");
            return;
        }

        if (!_challengeId.HasValue)
        {
            await Shell.Current.DisplayAlert("Error", "No challenge selected", "OK");
            return;
        }

        if (IsEditMode && _taskId.HasValue)
        {
            var task = await _taskService.GetTaskByIdAsync(_taskId.Value);
            if (task != null)
            {
                task.Name = Name;
                task.Icon = SelectedIcon;
                task.XpReward = XpReward;
                task.IsRequired = IsRequired;
                await _taskService.UpdateTaskAsync(task);
            }
        }
        else
        {
            var newTask = new ChallengeTask
            {
                ChallengeId = _challengeId.Value,
                Name = Name,
                Icon = SelectedIcon,
                XpReward = XpReward,
                IsRequired = IsRequired,
                SortOrder = 0,
                IsActive = true,
                CreatedAt = DateTime.Now
            };
            await _taskService.CreateTaskAsync(newTask);
        }

        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private async Task CancelAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}
