#if ANDROID
using Android.Content;
using Android.Media;
using Android.OS;
#endif

namespace FocusDot.Services;

/// <summary>
/// The soft buzz that ends a session. On Android, MAUI's Vibration API marks its
/// vibrations as touch feedback, which the OS silently drops when "touch
/// vibration" is off — so the buzz goes out as an alarm vibration instead, the
/// same category a timer finishing uses.
/// </summary>
public static class SessionBuzz
{
    const int DurationMs = 350;

    public static void Play()
    {
#if ANDROID
        var context = Android.App.Application.Context;
        var vibrator = OperatingSystem.IsAndroidVersionAtLeast(31)
            ? (context.GetSystemService(Context.VibratorManagerService) as VibratorManager)?.DefaultVibrator
            : context.GetSystemService(Context.VibratorService) as Vibrator;
        if (vibrator is null || !vibrator.HasVibrator)
            return;

        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            var effect = VibrationEffect.CreateOneShot(DurationMs, VibrationEffect.DefaultAmplitude)!;
            vibrator.Vibrate(effect, VibrationAttributes.CreateForUsage((int)VibrationAttributesUsageType.Alarm));
        }
        else if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            var effect = VibrationEffect.CreateOneShot(DurationMs, VibrationEffect.DefaultAmplitude)!;
            var attributes = new AudioAttributes.Builder().SetUsage(AudioUsageKind.Alarm)!.Build();
            vibrator.Vibrate(effect, attributes);
        }
        else
        {
#pragma warning disable CA1422 // the only API available below Android 8
            vibrator.Vibrate(DurationMs);
#pragma warning restore CA1422
        }
#else
        try
        {
            Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(DurationMs));
        }
        catch (FeatureNotSupportedException)
        {
        }
#endif
    }
}
