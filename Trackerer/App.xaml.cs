using Microsoft.Extensions.DependencyInjection;
using Trackerer.Data;

namespace Trackerer
{
    public partial class App : Application
    {
        public App(TrackererDbContext dbContext)
        {
            InitializeComponent();

            // Initialize database asynchronously without blocking the UI thread
            dbContext.InitializeAsync()
                .ContinueWith(t =>
                {
                    if (t.Exception != null)
                    {
                        // Handle initialization errors (log, show message, etc.)
                        // Example: Debug.WriteLine(t.Exception);
                    }
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
    }
}
