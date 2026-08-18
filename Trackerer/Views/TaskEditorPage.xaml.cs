using System.ComponentModel;
using Trackerer.ViewModels;

namespace Trackerer.Views;

public partial class TaskEditorPage : ContentPage
{
    private readonly TaskEditorViewModel _viewModel;

    public TaskEditorPage(TaskEditorViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        DrawingPad.StrokeChanged += (_, _) => _viewModel.IconDrawingData = DrawingPad.ToJson();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(TaskEditorViewModel.IconDrawingData)) return;

        // The pad itself is what sets IconDrawingData on every stroke (see the constructor),
        // so only reload the pad when the value changed for some other reason (e.g. loading an
        // existing task to edit) — otherwise this would fight the user's own strokes mid-draw.
        if (_viewModel.IconDrawingData != DrawingPad.ToJson())
        {
            DrawingPad.LoadFromJson(_viewModel.IconDrawingData);
        }
    }

    private void OnClearDrawingClicked(object sender, EventArgs e)
    {
        DrawingPad.Clear();
        _viewModel.IconDrawingData = DrawingPad.ToJson();
    }
}
