using System.Collections.ObjectModel;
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
    private IconKind _iconMode = IconKind.Preset;

    [ObservableProperty]
    private string? _customIconText;

    [ObservableProperty]
    private string? _iconDrawingData;

    [ObservableProperty]
    private int _xpReward = 10;

    [ObservableProperty]
    private TaskType _taskType = TaskType.Standard;

    [ObservableProperty]
    private int _pomodoroWorkMinutes = 25;

    [ObservableProperty]
    private int _pomodoroRestMinutes = 5;

    [ObservableProperty]
    private int _pomodoroRepeats = 4;

    [ObservableProperty]
    private string _quantityTargetText = "1";

    [ObservableProperty]
    private string _quantityUnit = string.Empty;

    [ObservableProperty]
    private bool _isRequired;

    [ObservableProperty]
    private bool _autoCompleteOnPhoto;

    [ObservableProperty]
    private bool _reminderEnabled;

    [ObservableProperty]
    private TimeSpan _reminderTime = TimeSpan.FromHours(8);

    [ObservableProperty]
    private bool _isEditMode;

    [ObservableProperty]
    private string _title = "Add Task";

    public ObservableCollection<IconChoiceViewModel> IconChoices { get; } =
        new(TaskIconGlyphs.All.Select(kv => new IconChoiceViewModel(kv.Key, kv.Value)));

    public bool IsPresetIconMode => IconMode == IconKind.Preset;
    public bool IsCustomIconMode => IconMode == IconKind.Custom;
    public bool IsDrawingIconMode => IconMode == IconKind.Drawing;

    public bool IsStandardTaskType => TaskType == TaskType.Standard;
    public bool IsPomodoroTaskType => TaskType == TaskType.Pomodoro;
    public bool IsQuantityTaskType => TaskType == TaskType.Quantity;

    partial void OnIconModeChanged(IconKind value)
    {
        OnPropertyChanged(nameof(IsPresetIconMode));
        OnPropertyChanged(nameof(IsCustomIconMode));
        OnPropertyChanged(nameof(IsDrawingIconMode));
    }

    partial void OnTaskTypeChanged(TaskType value)
    {
        OnPropertyChanged(nameof(IsStandardTaskType));
        OnPropertyChanged(nameof(IsPomodoroTaskType));
        OnPropertyChanged(nameof(IsQuantityTaskType));
    }

    public TaskEditorViewModel(ITaskService taskService)
    {
        _taskService = taskService;
        UpdateIconChoiceSelection();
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
                IconMode = task.IconKind;
                CustomIconText = task.CustomIconText;
                IconDrawingData = task.IconDrawingData;
                XpReward = task.XpReward;
                TaskType = task.TaskType;
                PomodoroWorkMinutes = task.PomodoroWorkMinutes;
                PomodoroRestMinutes = task.PomodoroRestMinutes;
                PomodoroRepeats = task.PomodoroRepeats;
                QuantityTargetText = task.QuantityTarget.ToString("0.##");
                QuantityUnit = task.QuantityUnit;
                IsRequired = task.IsRequired;
                AutoCompleteOnPhoto = task.AutoCompleteOnPhoto;
                ReminderEnabled = task.ReminderEnabled;
                ReminderTime = task.ReminderTime;
                UpdateIconChoiceSelection();
            }
        }
    }

    private void UpdateIconChoiceSelection()
    {
        foreach (var choice in IconChoices)
        {
            choice.IsSelected = choice.Value == SelectedIcon;
        }
    }

    [RelayCommand]
    private void SelectPresetIcon(TaskIcon icon)
    {
        SelectedIcon = icon;
        IconMode = IconKind.Preset;
        UpdateIconChoiceSelection();
    }

    [RelayCommand]
    private void SetIconMode(IconKind mode)
    {
        IconMode = mode;
    }

    [RelayCommand]
    private void SetTaskType(TaskType type)
    {
        TaskType = type;
    }

    [RelayCommand]
    private async Task SaveTaskAsync()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            await Shell.Current.DisplayAlert("Error", "Please enter a task name", "OK");
            return;
        }

        if (IconMode == IconKind.Custom && string.IsNullOrWhiteSpace(CustomIconText))
        {
            await Shell.Current.DisplayAlert("Error", "Please enter some text or an emoji for the icon", "OK");
            return;
        }

        if (TaskType == TaskType.Pomodoro)
        {
            if (PomodoroWorkMinutes < 1)
            {
                await Shell.Current.DisplayAlert("Error", "Work time must be at least 1 minute", "OK");
                return;
            }
            if (PomodoroRestMinutes < 0)
            {
                await Shell.Current.DisplayAlert("Error", "Rest time can't be negative", "OK");
                return;
            }
            if (PomodoroRepeats < 1)
            {
                await Shell.Current.DisplayAlert("Error", "Repeats must be at least 1", "OK");
                return;
            }
        }

        double quantityTarget = 1;
        if (TaskType == TaskType.Quantity)
        {
            if (!double.TryParse(QuantityTargetText, out quantityTarget) || quantityTarget <= 0)
            {
                await Shell.Current.DisplayAlert("Error", "Please enter a target greater than 0", "OK");
                return;
            }
            if (string.IsNullOrWhiteSpace(QuantityUnit))
            {
                await Shell.Current.DisplayAlert("Error", "Please enter a unit (e.g. L, glasses, pages)", "OK");
                return;
            }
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
                task.IconKind = IconMode;
                task.CustomIconText = CustomIconText;
                task.IconDrawingData = IconDrawingData;
                task.XpReward = XpReward;
                task.TaskType = TaskType;
                task.PomodoroWorkMinutes = PomodoroWorkMinutes;
                task.PomodoroRestMinutes = PomodoroRestMinutes;
                task.PomodoroRepeats = PomodoroRepeats;
                task.QuantityTarget = quantityTarget;
                task.QuantityUnit = QuantityUnit;
                task.IsRequired = IsRequired;
                task.AutoCompleteOnPhoto = AutoCompleteOnPhoto;
                task.ReminderEnabled = ReminderEnabled;
                task.ReminderMinuteOfDay = (int)ReminderTime.TotalMinutes;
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
                IconKind = IconMode,
                CustomIconText = CustomIconText,
                IconDrawingData = IconDrawingData,
                XpReward = XpReward,
                TaskType = TaskType,
                PomodoroWorkMinutes = PomodoroWorkMinutes,
                PomodoroRestMinutes = PomodoroRestMinutes,
                PomodoroRepeats = PomodoroRepeats,
                QuantityTarget = quantityTarget,
                QuantityUnit = QuantityUnit,
                IsRequired = IsRequired,
                AutoCompleteOnPhoto = AutoCompleteOnPhoto,
                ReminderEnabled = ReminderEnabled,
                ReminderMinuteOfDay = (int)ReminderTime.TotalMinutes,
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

/// <summary>One selectable cell in the preset-icon grid shown in the task editor.</summary>
public partial class IconChoiceViewModel : ObservableObject
{
    public TaskIcon Value { get; }
    public string Glyph { get; }

    [ObservableProperty]
    private bool _isSelected;

    public IconChoiceViewModel(TaskIcon value, string glyph)
    {
        Value = value;
        Glyph = glyph;
    }
}
