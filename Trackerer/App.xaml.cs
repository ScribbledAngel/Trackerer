using Trackerer.Data;

namespace Trackerer
{
    public partial class App : Application
    {
        // Taking TrackererDbContext here forces DI to construct the singleton (and so start
        // its background table-creation task) as early as possible, in parallel with the
        // rest of app startup. Every repository call awaits that same task before it runs a
        // query, so this constructor doesn't need to do anything with it directly.
        public App(TrackererDbContext dbContext)
        {
            InitializeComponent();

            // Surface any otherwise-unhandled exception instead of letting the app
            // silently die, so crashes show up in the device log (adb logcat) with
            // a stack trace instead of just "app stopped".
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                System.Diagnostics.Debug.WriteLine($"[UNHANDLED] {e.ExceptionObject}");

            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                System.Diagnostics.Debug.WriteLine($"[UNOBSERVED TASK] {e.Exception}");
                e.SetObserved();
            };
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
    }
}
