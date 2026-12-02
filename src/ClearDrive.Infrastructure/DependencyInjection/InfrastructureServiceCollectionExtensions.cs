using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Services;
using ClearDrive.Infrastructure.Cleanup;
using ClearDrive.Infrastructure.Cleanup.DependencyInjection;
using ClearDrive.Infrastructure.FileSystem;
using ClearDrive.Infrastructure.Scheduling;
using ClearDrive.Infrastructure.Storage;
using ClearDrive.Infrastructure.WindowsApi;
using Microsoft.Extensions.DependencyInjection;

namespace ClearDrive.Infrastructure.DependencyInjection;

/// <summary>
/// Registers implemented ClearDrive Infrastructure services into the dependency injection container.
/// Phase 3 enables non-destructive temporary file scanning while keeping file deletion
/// and Task Scheduler services (Phases 4–6) intentionally unregistered.
/// </summary>
public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddClearDriveInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Phase 1 read-only metadata & safety evaluators
        services.AddSingleton<ICleanupCategoryCatalog, CleanupCategoryCatalog>();
        services.AddSingleton<IPlatformInfoProvider, WindowsPlatformInfoProvider>();
        services.AddSingleton<DriveScopeEvaluator>();
        services.AddSingleton<PathSafetyEvaluator>();
        services.AddSingleton<SchedulingCapabilities>();

        // Phase 2 Windows logical drive discovery & storage analytics
        services.AddSingleton<ISystemDriveProvider, SystemDriveInfoProvider>();
        services.AddSingleton<DriveEligibilityPolicy>();
        services.AddSingleton<StorageAnalyticsCalculator>();
        services.AddSingleton<IDriveDiscoveryService, WindowsDriveDiscoveryService>();
        services.AddSingleton<DriveInventoryCoordinator>();

        // Phase 3 non-destructive temporary file scanner & target registry
        services.AddClearDriveCleanupScanning();

        // Phase 4 safe cleanup planning, file identity revalidation & controlled handle-based deletion
        services.AddClearDriveCleanupExecution();

        return services;
    }
}
