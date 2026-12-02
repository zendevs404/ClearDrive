using ClearDrive.Core.Interfaces;
using ClearDrive.Infrastructure.Cleanup.Scanning;
using ClearDrive.Infrastructure.Cleanup.Security;
using ClearDrive.Infrastructure.Cleanup.Targets;
using Microsoft.Extensions.DependencyInjection;

namespace ClearDrive.Infrastructure.Cleanup.DependencyInjection;

/// <summary>
/// Registers Phase 3 read-only temporary file scanning targets, path safety validation,
/// controlled filesystem enumeration, and scan session coordination.
/// Destructive cleanup executors remain unregistered until Phase 4.
/// </summary>
public static class CleanupServiceRegistration
{
    public static IServiceCollection AddClearDriveCleanupScanning(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Security & path validation
        services.AddSingleton<IPathSafetyValidator, PathSafetyValidator>();

        // Approved Phase 3 scanning target providers
        services.AddSingleton<ICleanupTargetProvider, UserTempTargetProvider>();
        services.AddSingleton<ICleanupTargetProvider, WindowsTempTargetProvider>();
        services.AddSingleton<ICleanupTargetProvider, UserCrashDumpTargetProvider>();
        services.AddSingleton<ICleanupTargetProvider, ThumbnailCacheTargetProvider>();
        services.AddSingleton<ICleanupTargetProvider, ShaderCacheTargetProvider>();
        services.AddSingleton<ICleanupTargetProvider, ApplicationCacheTargetProvider>();
        services.AddSingleton<CleanupTargetRegistry>();

        // Read-only enumeration & scanning engine
        services.AddSingleton<FileMetadataReader>();
        services.AddSingleton<CandidateEligibilityEvaluator>();
        services.AddSingleton<FileSystemEnumerator>();
        services.AddSingleton<ICleanupScanner, TemporaryFileScanner>();
        services.AddSingleton<ScanSessionCoordinator>();

        return services;
    }
}
