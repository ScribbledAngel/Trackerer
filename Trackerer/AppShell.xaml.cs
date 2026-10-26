using Trackerer.Views;

namespace Trackerer
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // Register routes for pages pushed via relative navigation (not part of the
            // TabBar/Shell visual tree declared in AppShell.xaml).
            Routing.RegisterRoute("taskeditor", typeof(TaskEditorPage));
            Routing.RegisterRoute("catchup", typeof(CatchUpPage));
            Routing.RegisterRoute("prtypeeditor", typeof(PRTypeEditorPage));
            Routing.RegisterRoute("prdetail", typeof(PRDetailPage));
            Routing.RegisterRoute("comparisonvalues", typeof(ComparisonMetricValuesPage));
            Routing.RegisterRoute("timelapse", typeof(TimelapsePage));
        }
    }
}
