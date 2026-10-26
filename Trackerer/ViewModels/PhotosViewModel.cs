using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using Trackerer.Models;
using Trackerer.Services;

namespace Trackerer.ViewModels;

public partial class PhotosViewModel : ObservableObject
{
    private readonly IChallengeService _challengeService;
    private readonly IPhotoService _photoService;

    [ObservableProperty]
    private Challenge? _currentChallenge;

    [ObservableProperty]
    private ObservableCollection<PhotoItemViewModel> _photos = new();

    [ObservableProperty]
    private DateTime _selectedDate = DateTime.Today;

    [ObservableProperty]
    private bool _isLoading;

    public PhotosViewModel(IChallengeService challengeService, IPhotoService photoService)
    {
        _challengeService = challengeService;
        _photoService = photoService;
    }

    [RelayCommand]
    private async Task LoadPhotosAsync()
    {
        IsLoading = true;

        try
        {
            CurrentChallenge = await _challengeService.GetActiveChallengeAsync();

            if (CurrentChallenge != null)
            {
                var photos = await _photoService.GetPhotosForDateAsync(CurrentChallenge.Id, SelectedDate);

                Photos.Clear();
                foreach (var photo in photos)
                {
                    Photos.Add(new PhotoItemViewModel(photo));
                }
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task CapturePhotoAsync()
    {
        if (CurrentChallenge == null) return;

        var photo = await _photoService.CapturePhotoAsync(CurrentChallenge.Id, SelectedDate);
        if (photo != null)
        {
            Photos.Insert(0, new PhotoItemViewModel(photo));
        }
    }

    [RelayCommand]
    private async Task SelectPhotoAsync()
    {
        if (CurrentChallenge == null) return;

        var photo = await _photoService.SelectPhotoFromGalleryAsync(CurrentChallenge.Id, SelectedDate);
        if (photo != null)
        {
            Photos.Insert(0, new PhotoItemViewModel(photo));
        }
    }

    [RelayCommand]
    private async Task DeletePhotoAsync(PhotoItemViewModel photoItem)
    {
        var result = await Shell.Current.DisplayAlert("Delete Photo", "Are you sure you want to delete this photo?", "Yes", "No");
        if (result)
        {
            await _photoService.DeletePhotoAsync(photoItem.Photo.Id);
            Photos.Remove(photoItem);
        }
    }

    [RelayCommand]
    private async Task UpdateCaptionAsync(PhotoItemViewModel photoItem)
    {
        var caption = await Shell.Current.DisplayPromptAsync("Edit Caption", "Enter a caption for this photo:", initialValue: photoItem.Photo.Caption);
        if (caption != null)
        {
            await _photoService.UpdatePhotoCaptionAsync(photoItem.Photo.Id, caption);
            photoItem.Caption = caption;
        }
    }

    [RelayCommand]
    private async Task ChangeDateAsync(int days)
    {
        SelectedDate = SelectedDate.AddDays(days);
        await LoadPhotosAsync();
    }

    [RelayCommand]
    private async Task MakeMovieAsync()
    {
        if (CurrentChallenge == null) return;
        await Shell.Current.GoToAsync($"timelapse?challengeId={CurrentChallenge.Id}");
    }
}

public partial class PhotoItemViewModel : ObservableObject
{
    public Photo Photo { get; }

    [ObservableProperty]
    private string _caption;

    public PhotoItemViewModel(Photo photo)
    {
        Photo = photo;
        Caption = photo.Caption;
    }

    public string TimestampText => Photo.Timestamp.ToString("h:mm tt");
    public string FilePath => Photo.FilePath;
}
