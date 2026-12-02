using ClearDrive.App.Navigation;
using ClearDrive.App.ViewModels;
using ClearDrive.Infrastructure.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

namespace ClearDrive.App.Services;

/// <summary>
/// Composition root registering all implemented Phase 1 & Phase 2 services and ViewModels.
/// Future-phase scanning, cleanup execution, and scheduling services remain unregistered.
/// </summary>
public static class AppServiceRegistration
{
    public static ServiceProvider BuildServiceProvider()
    {
        var services = new ServiceCollection();

        // Infrastructure (read-only metadata, safety evaluators, Phase 2 Windows drive discovery & analytics)
        services.AddClearDriveInfrastructure();

        // Application shell & shared state services
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<IDriveScopeStateService, DriveScopeStateService>();
        services.AddSingleton<IDriveInventoryStore, DriveInventoryStore>();
        services.AddSingleton<IScanSessionStore, ScanSessionStore>();
        services.AddSingleton<ICleanupExecutionSessionStore, CleanupExecutionSessionStore>();

        // Presentation ViewModels
        services.AddSingleton<MainWindowViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<DrivesViewModel>();
        services.AddTransient<CleanupViewModel>();
        services.AddTransient<ScheduleViewModel>();
        services.AddTransient<ActivityViewModel>();
        services.AddTransient<SettingsViewModel>();

        return services.BuildServiceProvider();
    }
}
