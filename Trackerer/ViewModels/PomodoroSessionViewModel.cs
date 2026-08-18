using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trackerer.Models;
using Trackerer.Services;

namespace Trackerer.ViewModels;

public enum PomodoroPhase
{
    NotStarted,
    Work,
    Rest,
    Completed,
    Failed
}

/// <summary>
/// Drives one Pomodoro repeat: a work countdown that must be watched to completion, then an
/// optional rest countdown that — unlike work — doesn't require the user to stay. The repeat
/// is recorded as complete the instant work finishes; rest is just a cool-down, not a gate.
/// </summary>
public partial class PomodoroSessionViewModel : ObservableObject
{
    private readonly ITaskService _taskService;
    private ChallengeTask? _task;
    private DateTime _date;
    private IDispatcherTimer? _timer;
    private Window? _window;
    private bool _leftDuringWork;

    [ObservableProperty]
    private string _taskName = string.Empty;

    [ObservableProperty]
    private int _totalRepeats;

    [ObservableProperty]
    private int _repeatsCompleted;

    [ObservableProperty]
    private int _workMinutes;

    [ObservableProperty]
    private int _restMinutes;

    [ObservableProperty]
    private PomodoroPhase _phase = PomodoroPhase.NotStarted;

    [ObservableProperty]
    private int _remainingSeconds;

    [ObservableProperty]
    private string _timeDisplay = "00:00";

    [ObservableProperty]
    private bool _keepScreenOn = true;

    public bool IsNotStarted => Phase == PomodoroPhase.NotStarted;
    public bool IsWork => Phase == PomodoroPhase.Work;
    public bool IsRest => Phase == PomodoroPhase.Rest;
    public bool IsCompleted => Phase == PomodoroPhase.Completed;
    public bool IsFailed => Phase == PomodoroPhase.Failed;
    public bool IsFinished => IsCompleted || IsFailed;

    /// <summary>Raised when the page should pop this modal off screen.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>Raised whenever KeepScreenOn changes, so the page can apply/clear the platform wake lock.</summary>
    public event EventHandler<bool>? KeepScreenOnChanged;

    /// <summary>
    /// Raised when the user asks to leave while Phase is Work (via the in-page button — the
    /// hardware back button is handled separately by the page itself). The page shows the
    /// confirmation and, if confirmed, calls <see cref="ConfirmLeaveDuringWork"/>.
    /// </summary>
    public event EventHandler? LeaveDuringWorkRequested;

    public PomodoroSessionViewModel(ITaskService taskService)
    {
        _taskService = taskService;
    }

    partial void OnPhaseChanged(PomodoroPhase value)
    {
        OnPropertyChanged(nameof(IsNotStarted));
        OnPropertyChanged(nameof(IsWork));
        OnPropertyChanged(nameof(IsRest));
        OnPropertyChanged(nameof(IsCompleted));
        OnPropertyChanged(nameof(IsFailed));
        OnPropertyChanged(nameof(IsFinished));
    }

    partial void OnKeepScreenOnChanged(bool value) => KeepScreenOnChanged?.Invoke(this, value);

    public void Initialize(ChallengeTask task, DateTime date, int repeatsAlreadyCompleted)
    {
        _task = task;
        _date = date;
        TaskName = task.Name;
        TotalRepeats = task.PomodoroRepeats;
        RepeatsCompleted = repeatsAlreadyCompleted;
        WorkMinutes = task.PomodoroWorkMinutes;
        RestMinutes = task.PomodoroRestMinutes;
        Phase = PomodoroPhase.NotStarted;
    }

    [RelayCommand]
    private void Start()
    {
        if (_task == null) return;
        _leftDuringWork = false;
        HookWindowEvents();
        BeginCountdown(PomodoroPhase.Work, _task.PomodoroWorkMinutes * 60);
    }

    [RelayCommand]
    private void EndRestEarly()
    {
        if (Phase == PomodoroPhase.Rest)
        {
            FinishRepeat();
        }
    }

    /// <summary>Bound to the "I need to stop" button, only visible/enabled during Work.</summary>
    [RelayCommand]
    private void RequestLeave()
    {
        if (Phase == PomodoroPhase.Work)
        {
            LeaveDuringWorkRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>No-penalty close — only reachable from NotStarted or after the repeat is finished/failed.</summary>
    [RelayCommand]
    private void Close()
    {
        UnhookWindowEvents();
        _timer?.Stop();
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Called by the page once the user has confirmed (via back button or the "I need to stop"
    /// button) that they want to leave during Work. Marks the repeat failed; the page is
    /// responsible for actually popping the modal afterward.
    /// </summary>
    public void ConfirmLeaveDuringWork() => FailAndStop();

    private void BeginCountdown(PomodoroPhase phase, int seconds)
    {
        Phase = phase;
        RemainingSeconds = seconds;
        UpdateTimeDisplay();

        _timer?.Stop();
        _timer = Application.Current?.Dispatcher.CreateTimer();
        if (_timer == null) return;
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += OnTimerTick;
        _timer.Start();
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        RemainingSeconds--;
        UpdateTimeDisplay();
        if (RemainingSeconds > 0) return;

        _timer?.Stop();
        if (Phase == PomodoroPhase.Work)
        {
            _ = OnWorkFinishedAsync();
        }
        else if (Phase == PomodoroPhase.Rest)
        {
            FinishRepeat();
        }
    }

    private void UpdateTimeDisplay()
    {
        var span = TimeSpan.FromSeconds(Math.Max(0, RemainingSeconds));
        TimeDisplay = $"{(int)span.TotalMinutes:D2}:{span.Seconds:D2}";
    }

    private async Task OnWorkFinishedAsync()
    {
        // Work survived to the end — the repeat is secured right now. Whatever happens during
        // rest (leaving, ending it early, or letting it run out) can no longer undo that.
        UnhookWindowEvents();

        if (_task != null)
        {
            RepeatsCompleted = await _taskService.CompletePomodoroRepeatAsync(_task.Id, _date);
        }

        if (_task != null && _task.PomodoroRestMinutes > 0)
        {
            BeginCountdown(PomodoroPhase.Rest, _task.PomodoroRestMinutes * 60);
        }
        else
        {
            FinishRepeat();
        }
    }

    private void FinishRepeat()
    {
        _timer?.Stop();
        UnhookWindowEvents();
        Phase = PomodoroPhase.Completed;
    }

    private void FailAndStop()
    {
        _timer?.Stop();
        UnhookWindowEvents();
        Phase = PomodoroPhase.Failed;
    }

    private void HookWindowEvents()
    {
        _window = Application.Current?.Windows.FirstOrDefault();
        if (_window == null) return;
        _window.Stopped += OnWindowStopped;
        _window.Resumed += OnWindowResumed;
    }

    private void UnhookWindowEvents()
    {
        if (_window == null) return;
        _window.Stopped -= OnWindowStopped;
        _window.Resumed -= OnWindowResumed;
        _window = null;
    }

    private void OnWindowStopped(object? sender, EventArgs e)
    {
        // Window.Stopped fires when the app is truly backgrounded (home button, app switch,
        // opening another app) — unlike Deactivated, it does NOT fire just because the screen
        // timed out and went to sleep while this app stayed on top. That's exactly the
        // distinction we need: screen sleeping must not fail the task, actually leaving must.
        //
        // We can't show anything right now (the app isn't in the foreground), so just remember
        // it happened and fail once the user comes back, in OnWindowResumed.
        if (Phase == PomodoroPhase.Work)
        {
            _leftDuringWork = true;
        }
    }

    private void OnWindowResumed(object? sender, EventArgs e)
    {
        if (_leftDuringWork && Phase == PomodoroPhase.Work)
        {
            FailAndStop();
        }
    }
}
