#if ANDROID
using AndroidX.Core.View;
#endif

namespace FocusDot.Services;

/// <summary>
/// Controls what the OS draws around the app: during a session the status and
/// navigation bars are hidden and the screen is kept awake, so the dot really is
/// the only thing on the screen.
/// </summary>
public static class ScreenChrome
{
    public static void EnterFocus()
    {
        DeviceDisplay.Current.KeepScreenOn = true;
#if ANDROID
        var controller = GetController();
        if (controller is null)
            return;
        controller.SystemBarsBehavior = WindowInsetsControllerCompat.BehaviorShowTransientBarsBySwipe;
        controller.Hide(WindowInsetsCompat.Type.SystemBars());
#endif
    }

    public static void ExitFocus()
    {
        DeviceDisplay.Current.KeepScreenOn = false;
#if ANDROID
        GetController()?.Show(WindowInsetsCompat.Type.SystemBars());
#endif
    }

    /// <summary>Dark status-bar icons on the white theme, light icons on the black one.</summary>
    public static void MatchTheme()
    {
#if ANDROID
        var controller = GetController();
        if (controller is null)
            return;
        var light = Application.Current?.RequestedTheme != AppTheme.Dark;
        controller.AppearanceLightStatusBars = light;
        controller.AppearanceLightNavigationBars = light;
#endif
    }

#if ANDROID
    static WindowInsetsControllerCompat? GetController()
    {
        var window = Platform.CurrentActivity?.Window;
        return window is null ? null : WindowCompat.GetInsetsController(window, window.DecorView);
    }
#endif
}
