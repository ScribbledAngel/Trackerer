using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trackerer.Data.Repositories;
using Trackerer.Models;
using Trackerer.Services;

namespace Trackerer.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly IChallengeService _challengeService;
    private readonly IXpService _xpService;
    private readonly ITaskService _taskService;
    private readonly IDailyProgressRepository _dailyProgressRepository;

    [ObservableProperty]
    private Challenge? _currentChallenge;

    [ObservableProperty]
    private int _currentDay;

    [ObservableProperty]
    private int _currentXp;

    [ObservableProperty]
    private int _currentLevel;

    [ObservableProperty]
    private double _levelProgress;

    [ObservableProperty]
    private int _currentStreak;

    [ObservableProperty]
    private int _longestStreak;

    [ObservableProperty]
    private double _dailyCompletion;

    [ObservableProperty]
    private int _tasksCompleted;

    [ObservableProperty]
    private int _tasksTotal;

    [ObservableProperty]
    private bool _isLoading;

    public DashboardViewModel(
        IChallengeService challengeService,
        IXpService xpService,
        ITaskService taskService,
        Data.Repositories.IDailyProgressRepository dailyProgressRepository)
    {
        _challengeService = challengeService;
        _xpService = xpService;
        _taskService = taskService;
        _dailyProgressRepository = dailyProgressRepository;
    }

    [RelayCommand]
    private async Task LoadDashboardAsync()
    {
        IsLoading = true;

        try
        {
            CurrentChallenge = await _challengeService.GetActiveChallengeAsync();

            if (CurrentChallenge != null)
            {
                var wasExtended = await _challengeService.CheckAndApplyDailyResetAsync(CurrentChallenge.Id);
                if (wasExtended)
                {
                    CurrentChallenge = await _challengeService.GetActiveChallengeAsync();
                    await Shell.Current.DisplayAlert(
                        "Day Extended",
                        "A required task was missed, so that day has been extended — finish it today to keep your progress. You've got this!",
                        "OK");
                }

                // Reconcile "photo" tasks in case a photo was taken without the Tasks tab
                // having been opened since (see ChallengeTask.AutoCompleteOnPhoto).
                await _taskService.SyncPhotoTaskCompletionsAsync(CurrentChallenge.Id, DateTime.Today);

                CurrentDay = CurrentChallenge!.CurrentDay;
                CurrentXp = await _xpService.GetCurrentXpAsync(CurrentChallenge.Id);
                CurrentLevel = await _xpService.GetCurrentLevelAsync(CurrentChallenge.Id);
                LevelProgress = await _xpService.GetLevelProgressAsync(CurrentChallenge.Id);
                CurrentStreak = await _xpService.GetCurrentStreakAsync(CurrentChallenge.Id);
                LongestStreak = await _xpService.GetLongestStreakAsync(CurrentChallenge.Id);

                var todayProgress = await _dailyProgressRepository.GetProgressForDateAsync(CurrentChallenge.Id, DateTime.Today);
                if (todayProgress != null)
                {
                    DailyCompletion = todayProgress.CompletionPercentage;
                    TasksCompleted = todayProgress.TasksCompleted;
                    TasksTotal = todayProgress.TasksTotal;
                }
                else
                {
                    DailyCompletion = 0;
                    TasksCompleted = 0;
                    var tasks = await _taskService.GetActiveTasksAsync(CurrentChallenge.Id);
                    TasksTotal = tasks.Count;
                }
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task NavigateToTasksAsync()
    {
        // Absolute path now that Dashboard/Tasks/etc. live under the "challenges" TabBar
        // (see AppShell.xaml) rather than directly at the Shell root.
        await Shell.Current.GoToAsync("//challenges/tasks");
    }

    [RelayCommand]
    private async Task NavigateToPhotosAsync()
    {
        await Shell.Current.GoToAsync("//challenges/photos");
    }

    [RelayCommand]
    private async Task NavigateToStatisticsAsync()
    {
        await Shell.Current.GoToAsync("//challenges/statistics");
    }

    [RelayCommand]
    private async Task GoHomeAsync()
    {
        await Shell.Current.GoToAsync("//home");
    }
}
