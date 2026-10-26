using FocusDot.Services;
using FocusDot.Views;

namespace FocusDot;

public partial class App : Application
{
	readonly FocusProgress _progress;

	public App(FocusProgress progress)
	{
		InitializeComponent();
		_progress = progress;
		RequestedThemeChanged += (_, _) => ScreenChrome.MatchTheme();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var window = new Window(new NavigationPage(new MenuPage(_progress)));
		window.Activated += (_, _) => ScreenChrome.MatchTheme();
		return window;
	}
}
