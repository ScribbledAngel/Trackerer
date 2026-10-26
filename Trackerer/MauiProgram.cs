using Microsoft.Extensions.Logging;
using Plugin.LocalNotification;
using Trackerer.Data;
using Trackerer.Data.Repositories;
using Trackerer.Services;
using Trackerer.ViewModels;
using Trackerer.Views;

namespace Trackerer
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseLocalNotification()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");

                    // Dusk Bonfire UI: Inter for everyday UI, Space Grotesk for
                    // PR numbers / achievement headings (see UI.docx).
                    fonts.AddFont("Inter-Regular.ttf", "InterRegular");
                    fonts.AddFont("Inter-Medium.ttf", "InterMedium");
                    fonts.AddFont("Inter-SemiBold.ttf", "InterSemiBold");
                    fonts.AddFont("Inter-Bold.ttf", "InterBold");
                    fonts.AddFont("SpaceGrotesk-Regular.ttf", "SpaceGroteskRegular");
                    fonts.AddFont("SpaceGrotesk-Medium.ttf", "SpaceGroteskMedium");
                    fonts.AddFont("SpaceGrotesk-Bold.ttf", "SpaceGroteskBold");
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            // Database
            // Table creation is kicked off immediately in TrackererDbContext's constructor and
            // every repository call awaits that same task before touching the database (see
            // Repository<T>.EnsureInitializedAsync). That fixes the original crash (pages
            // querying the DB before tables existed) without blocking the UI thread — an
            // earlier attempt that called .GetAwaiter().GetResult() here deadlocked the main
            // thread instead and got the app killed as an ANR.
            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "trackerer.db3");
            builder.Services.AddSingleton(sp => new TrackererDbContext(dbPath));

            // Repositories
            builder.Services.AddSingleton<IChallengeRepository, ChallengeRepository>();
            builder.Services.AddSingleton<ITaskRepository, TaskRepository>();
            builder.Services.AddSingleton<ITaskCompletionRepository, TaskCompletionRepository>();
            builder.Services.AddSingleton<IDailyProgressRepository, DailyProgressRepository>();
            builder.Services.AddSingleton<IPhotoRepository, PhotoRepository>();
            builder.Services.AddSingleton<IUserProgressRepository, UserProgressRepository>();
            builder.Services.AddSingleton<IAchievementRepository, AchievementRepository>();
            builder.Services.AddSingleton<IPRTypeRepository, PRTypeRepository>();
            builder.Services.AddSingleton<IComparisonMetricTypeRepository, ComparisonMetricTypeRepository>();
            builder.Services.AddSingleton<IComparisonMetricValueRepository, ComparisonMetricValueRepository>();
            builder.Services.AddSingleton<IPREntryRepository, PREntryRepository>();
            builder.Services.AddSingleton<IPhotoAlignmentRepository, PhotoAlignmentRepository>();
            builder.Services.AddSingleton<ITimelapseSettingsRepository, TimelapseSettingsRepository>();

            // Services
            builder.Services.AddSingleton<IPermissionService, PermissionService>();
            builder.Services.AddSingleton<ITaskReminderService, TaskReminderService>();
            builder.Services.AddSingleton<IAchievementService, AchievementService>();
            builder.Services.AddSingleton<IXpService, XpService>();
            builder.Services.AddSingleton<IChallengeService, ChallengeService>();
            builder.Services.AddSingleton<ITaskService, TaskService>();
            builder.Services.AddSingleton<IPhotoService, PhotoService>();
            builder.Services.AddSingleton<IStatisticsService, StatisticsService>();
            builder.Services.AddSingleton<IPRService, PRService>();
            builder.Services.AddSingleton<IBackupService, BackupService>();
            builder.Services.AddSingleton<IImageAlignmentService, ImageAlignmentService>();
            builder.Services.AddSingleton<ITimelapseService, TimelapseService>();
#if ANDROID
            builder.Services.AddSingleton<IFaceDetectionService, AndroidFaceDetectionService>();
            builder.Services.AddSingleton<IVideoEncoderService, AndroidVideoEncoderService>();
#else
            builder.Services.AddSingleton<IFaceDetectionService, NoFaceDetectionService>();
            builder.Services.AddSingleton<IVideoEncoderService, UnsupportedVideoEncoderService>();
#endif

            // ViewModels
            builder.Services.AddTransient<DashboardViewModel>();
            builder.Services.AddTransient<TasksViewModel>();
            builder.Services.AddTransient<PhotosViewModel>();
            builder.Services.AddTransient<StatisticsViewModel>();
            builder.Services.AddTransient<SettingsViewModel>();
            builder.Services.AddTransient<TaskEditorViewModel>();
            builder.Services.AddTransient<CatchUpViewModel>();
            builder.Services.AddTransient<PomodoroSessionViewModel>();
            builder.Services.AddTransient<HomeViewModel>();
            builder.Services.AddTransient<PRListViewModel>();
            builder.Services.AddTransient<PRTypeEditorViewModel>();
            builder.Services.AddTransient<PRDetailViewModel>();
            builder.Services.AddTransient<ComparisonMetricTypesViewModel>();
            builder.Services.AddTransient<ComparisonMetricValuesViewModel>();
            builder.Services.AddTransient<TimelapseViewModel>();

            // Pages
            builder.Services.AddTransient<DashboardPage>();
            builder.Services.AddTransient<TasksPage>();
            builder.Services.AddTransient<PhotosPage>();
            builder.Services.AddTransient<StatisticsPage>();
            builder.Services.AddTransient<SettingsPage>();
            builder.Services.AddTransient<TaskEditorPage>();
            builder.Services.AddTransient<CatchUpPage>();
            builder.Services.AddTransient<PomodoroSessionPage>();
            builder.Services.AddTransient<HomePage>();
            builder.Services.AddTransient<PRListPage>();
            builder.Services.AddTransient<PRTypeEditorPage>();
            builder.Services.AddTransient<PRDetailPage>();
            builder.Services.AddTransient<ComparisonMetricTypesPage>();
            builder.Services.AddTransient<ComparisonMetricValuesPage>();
            builder.Services.AddTransient<TimelapsePage>();

            return builder.Build();
        }
    }
}
