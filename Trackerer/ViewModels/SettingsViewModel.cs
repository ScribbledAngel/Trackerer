using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using Trackerer.Models;
using Trackerer.Services;

namespace Trackerer.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly IChallengeService _challengeService;
    private readonly ITaskService _taskService;
    private readonly IBackupService _backupService;

    [ObservableProperty]
    private Challenge? _currentChallenge;

    [ObservableProperty]
    private int _currentDay;

    [ObservableProperty]
    private DateTime _projectedEndDate;

    [ObservableProperty]
    private ObservableCollection<ChallengeTask> _tasks = new();

    [ObservableProperty]
    private string _newChallengeName = string.Empty;

    [ObservableProperty]
    private int _newChallengeDuration = 30;

    [ObservableProperty]
    private string _editChallengeName = string.Empty;

    [ObservableProperty]
    private int _editChallengeDuration = 30;

    [ObservableProperty]
    private DateTime _editChallengeStartDate = DateTime.Today;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isExportingBackup;

    public SettingsViewModel(IChallengeService challengeService, ITaskService taskService, IBackupService backupService)
    {
        _challengeService = challengeService;
        _taskService = taskService;
        _backupService = backupService;
    }

    [RelayCommand]
    private async Task LoadSettingsAsync()
    {
        IsLoading = true;

        try
        {
            CurrentChallenge = await _challengeService.GetActiveChallengeAsync();

            if (CurrentChallenge != null)
            {
                EditChallengeName = CurrentChallenge.Name;
                EditChallengeDuration = CurrentChallenge.Duration;
                EditChallengeStartDate = CurrentChallenge.StartDate.Date;
                CurrentDay = await _challengeService.GetCurrentDayAsync(CurrentChallenge.Id);
                ProjectedEndDate = await _challengeService.GetProjectedEndDateAsync(CurrentChallenge.Id);

                var tasks = await _taskService.GetTasksForChallengeAsync(CurrentChallenge.Id);
                Tasks = new ObservableCollection<ChallengeTask>(tasks);
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task CreateChallengeAsync()
    {
        if (string.IsNullOrWhiteSpace(NewChallengeName))
        {
            await Shell.Current.DisplayAlert("Error", "Please enter a challenge name", "OK");
            return;
        }

        if (NewChallengeDuration < 1)
        {
            await Shell.Current.DisplayAlert("Error", "Duration must be at least 1 day", "OK");
            return;
        }

        await _challengeService.CreateChallengeAsync(NewChallengeName, NewChallengeDuration);

        NewChallengeName = string.Empty;
        NewChallengeDuration = 30;

        await Shell.Current.DisplayAlert("Success", "Challenge created successfully!", "OK");
        await LoadSettingsAsync();
    }

    [RelayCommand]
    private async Task AddTaskAsync()
    {
        if (CurrentChallenge == null) return;
        await Shell.Current.GoToAsync($"taskeditor?challengeId={CurrentChallenge.Id}");
    }

    [RelayCommand]
    private async Task EditTaskAsync(ChallengeTask task)
    {
        await Shell.Current.GoToAsync($"taskeditor?taskId={task.Id}");
    }

    [RelayCommand]
    private async Task DeleteTaskAsync(ChallengeTask task)
    {
        var confirmed = await Shell.Current.DisplayAlert(
            "Remove Task",
            $"Are you sure you want to remove '{task.Name}'?",
            "Yes", "No");
        if (!confirmed) return;

        var choice = await Shell.Current.DisplayActionSheet(
            "Keep its progress history, or delete everything?",
            "Cancel",
            null,
            "Archive (keep progress)",
            "Delete Completely");

        switch (choice)
        {
            case "Archive (keep progress)":
                await _taskService.ArchiveTaskAsync(task.Id);
                Tasks.Remove(task);
                break;
            case "Delete Completely":
                await _taskService.DeleteTaskCompletelyAsync(task.Id);
                Tasks.Remove(task);
                break;
            // "Cancel", dismissed, or null (back button) — leave the task untouched.
        }
    }

    [RelayCommand]
    private async Task SaveChallengeChangesAsync()
    {
        if (CurrentChallenge == null) return;

        if (string.IsNullOrWhiteSpace(EditChallengeName))
        {
            await Shell.Current.DisplayAlert("Error", "Please enter a challenge name", "OK");
            return;
        }

        if (EditChallengeDuration < 1)
        {
            await Shell.Current.DisplayAlert("Error", "Duration must be at least 1 day", "OK");
            return;
        }

        CurrentChallenge.Name = EditChallengeName;
        CurrentChallenge.Duration = EditChallengeDuration;
        CurrentChallenge.StartDate = EditChallengeStartDate.Date;
        // EndDate is purely informational display now (the day count itself is streak-derived,
        // see GetCurrentDayAsync) — keep it roughly in sync so "Ends {date}" still reads sensibly.
        CurrentChallenge.EndDate = CurrentChallenge.StartDate.AddDays(EditChallengeDuration - 1);

        await _challengeService.UpdateChallengeAsync(CurrentChallenge);
        await Shell.Current.DisplayAlert("Success", "Challenge updated", "OK");
        await LoadSettingsAsync();
    }

    [RelayCommand]
    private async Task ExportBackupAsync()
    {
        if (IsExportingBackup) return;

        IsExportingBackup = true;
        try
        {
            var zipPath = await _backupService.CreateBackupZipAsync();

            // Hand off to the OS share sheet — the only permission-free way to get a file out
            // of this app's private storage on Android (save to Drive, a file manager, email,
            // etc.). We never write anywhere outside our own sandbox ourselves.
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Save Trackerer Backup",
                File = new ShareFile(zipPath)
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error exporting backup: {ex}");
            await Shell.Current.DisplayAlert("Error", "Couldn't create the backup. Please try again.", "OK");
        }
        finally
        {
            IsExportingBackup = false;
        }
    }

    [RelayCommand]
    private async Task EndChallengeAsync()
    {
        if (CurrentChallenge == null) return;

        var result = await Shell.Current.DisplayAlert("End Challenge", "Are you sure you want to end this challenge?", "Yes", "No");
        if (result)
        {
            await _challengeService.EndChallengeAsync(CurrentChallenge.Id);
            await Shell.Current.DisplayAlert("Success", "Challenge ended", "OK");
            await LoadSettingsAsync();
        }
    }
}
