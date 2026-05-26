using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using Trackerer.Models;
using Trackerer.Services;

namespace Trackerer.ViewModels;

public partial class StatisticsViewModel : ObservableObject
{
    private readonly IChallengeService _challengeService;
    private readonly IStatisticsService _statisticsService;

    [ObservableProperty]
    private Challenge? _currentChallenge;

    [ObservableProperty]
    private StatisticsSummary? _summary;

    [ObservableProperty]
    private ObservableCollection<ChartDataPoint> _weeklyCompletionData = new();

    [ObservableProperty]
    private ObservableCollection<ChartDataPoint> _monthlyCompletionData = new();

    [ObservableProperty]
    private ObservableCollection<ChartDataPoint> _weeklyXpData = new();

    [ObservableProperty]
    private ObservableCollection<ChartDataPoint> _monthlyXpData = new();

    [ObservableProperty]
    private string _selectedPeriod = "Weekly";

    [ObservableProperty]
    private bool _isLoading;

    public StatisticsViewModel(IChallengeService challengeService, IStatisticsService statisticsService)
    {
        _challengeService = challengeService;
        _statisticsService = statisticsService;
    }

    [RelayCommand]
    private async Task LoadStatisticsAsync()
    {
        IsLoading = true;

        try
        {
            CurrentChallenge = await _challengeService.GetActiveChallengeAsync();

            if (CurrentChallenge != null)
            {
                Summary = await _statisticsService.GetStatisticsSummaryAsync(CurrentChallenge.Id);

                var weeklyCompletion = await _statisticsService.GetWeeklyCompletionDataAsync(CurrentChallenge.Id);
                WeeklyCompletionData = new ObservableCollection<ChartDataPoint>(weeklyCompletion);

                var monthlyCompletion = await _statisticsService.GetMonthlyCompletionDataAsync(CurrentChallenge.Id);
                MonthlyCompletionData = new ObservableCollection<ChartDataPoint>(monthlyCompletion);

                var weeklyXp = await _statisticsService.GetWeeklyXpDataAsync(CurrentChallenge.Id);
                WeeklyXpData = new ObservableCollection<ChartDataPoint>(weeklyXp);

                var monthlyXp = await _statisticsService.GetMonthlyXpDataAsync(CurrentChallenge.Id);
                MonthlyXpData = new ObservableCollection<ChartDataPoint>(monthlyXp);
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void ChangePeriod(string period)
    {
        SelectedPeriod = period;
    }
}
