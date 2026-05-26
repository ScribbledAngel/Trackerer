using Trackerer.Views;

namespace Trackerer
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // Register routes for modal pages
            Routing.RegisterRoute("taskeditor", typeof(TaskEditorPage));
        }
    }
}
