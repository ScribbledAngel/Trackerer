using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trackerer.Models;
using Trackerer.Services;

namespace Trackerer.ViewModels;

public partial class TimelapseViewModel : ObservableObject, IQueryAttributable
{
    private readonly ITimelapseService _timelapseService;
    private readonly IVideoEncoderService _videoEncoderService;
    private int _challengeId;
    private CancellationTokenSource? _generationCts;

    [ObservableProperty]
    private ObservableCollection<TimelapsePhotoItemViewModel> _photos = new();

    [ObservableProperty]
    private double _frameDurationSeconds = 0.5;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isGenerating;

    [ObservableProperty]
    private double _generationProgress;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private string? _outputVideoPath;

    public bool IsVideoEncodingSupported => _videoEncoderService.IsSupported;
    public bool HasPhotos => Photos.Count > 0;

    public TimelapseViewModel(ITimelapseService timelapseService, IVideoEncoderService videoEncoderService)
    {
        _timelapseService = timelapseService;
        _videoEncoderService = videoEncoderService;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("challengeId", out var challengeId))
        {
            _challengeId = int.Parse(challengeId.ToString()!);
            _ = LoadAsync().ContinueWith(t =>
            {
                System.Diagnostics.Debug.WriteLine(t.Exception);
            }, TaskContinuationOptions.OnlyOnFaulted);
        }
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var photos = await _timelapseService.GetOrderedPhotosAsync(_challengeId);
            var settings = await _timelapseService.GetOrCreateSettingsAsync(_challengeId);

            FrameDurationSeconds = settings.FrameDurationMs / 1000.0;
            var referencePhotoId = settings.ReferencePhotoId ?? photos.LastOrDefault()?.Id;

            Photos.Clear();
            foreach (var photo in photos)
            {
                Photos.Add(new TimelapsePhotoItemViewModel(photo) { IsReference = photo.Id == referencePhotoId });
            }
            OnPropertyChanged(nameof(HasPhotos));

            OutputVideoPath = settings.OutputFilePath != null && File.Exists(settings.OutputFilePath)
                ? settings.OutputFilePath
                : null;

            StatusMessage = string.Empty;
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task SelectReferenceAsync(TimelapsePhotoItemViewModel item)
    {
        if (IsGenerating) return;

        foreach (var photo in Photos)
        {
            photo.IsReference = photo == item;
        }

        await _timelapseService.SaveSettingsAsync(_challengeId, item.Photo.Id, (int)(FrameDurationSeconds * 1000));
    }

    partial void OnFrameDurationSecondsChanged(double value)
    {
        var referencePhotoId = Photos.FirstOrDefault(p => p.IsReference)?.Photo.Id;
        _ = _timelapseService.SaveSettingsAsync(_challengeId, referencePhotoId, (int)(value * 1000));
    }

    [RelayCommand]
    private async Task GenerateMovieAsync()
    {
        if (IsGenerating || !HasPhotos) return;

        IsGenerating = true;
        GenerationProgress = 0;
        StatusMessage = "Starting…";
        _generationCts = new CancellationTokenSource();

        try
        {
            var progressReporter = new Progress<TimelapseProgress>(p =>
            {
                GenerationProgress = p.Fraction;
                StatusMessage = p.Stage;
            });

            var result = await _timelapseService.GenerateAsync(_challengeId, progressReporter, _generationCts.Token);

            OutputVideoPath = result.OutputFilePath;
            StatusMessage = result.FallbackCount > 0
                ? $"Done — {result.FallbackCount} of {result.TotalPhotos} photo(s) had no face detected and were just centered."
                : $"Done — movie made from {result.TotalPhotos} photos.";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Cancelled.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            await Shell.Current.DisplayAlert("Couldn't make the movie", ex.Message, "OK");
        }
        finally
        {
            IsGenerating = false;
            GenerationProgress = 0;
            _generationCts = null;
        }
    }

    [RelayCommand]
    private void CancelGeneration()
    {
        _generationCts?.Cancel();
    }

    [RelayCommand]
    private async Task ShareAsync()
    {
        if (string.IsNullOrEmpty(OutputVideoPath) || !File.Exists(OutputVideoPath)) return;

        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = "Share your progress movie",
            File = new ShareFile(OutputVideoPath)
        });
    }

    [RelayCommand]
    private async Task PlayMovieAsync()
    {
        if (string.IsNullOrEmpty(OutputVideoPath) || !File.Exists(OutputVideoPath)) return;

        // Hands off to whatever video player the device already has rather than embedding one —
        // simpler and sidesteps CommunityToolkit.Maui.MediaElement's Android/Media3 version
        // coupling (its 7.x release crashes with AbstractMethodError against newer Media3 here).
        await Launcher.Default.OpenAsync(new OpenFileRequest("Progress Movie", new ReadOnlyFile(OutputVideoPath)));
    }
}

public partial class TimelapsePhotoItemViewModel : ObservableObject
{
    public Photo Photo { get; }

    [ObservableProperty]
    private bool _isReference;

    public TimelapsePhotoItemViewModel(Photo photo)
    {
        Photo = photo;
    }

    public string FilePath => Photo.FilePath;
    public string DateText => Photo.Date.ToString("MMM d");
}
