using ClearDrive.Core.Interfaces;
using ClearDrive.Infrastructure.Cleanup.Execution;
using ClearDrive.Infrastructure.Cleanup.Planning;
using ClearDrive.Infrastructure.Cleanup.Validation;
using Microsoft.Extensions.DependencyInjection;

namespace ClearDrive.Infrastructure.Cleanup.DependencyInjection;

/// <summary>
/// Registers Phase 4 safe cleanup planning, two-stage handle-backed file revalidation,
/// Windows handle-based deletion, sequential executor, local audit logger, and session coordinator.
/// </summary>
public static class CleanupExecutionRegistration
{
    public static IServiceCollection AddClearDriveCleanupExecution(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<FileHandleManager>();
        services.AddSingleton<IFileIdentityProvider>(sp => sp.GetRequiredService<FileHandleManager>());
        services.AddSingleton<IFileRevalidationService, FileRevalidationService>();
        services.AddSingleton<ICleanupPlanner, CleanupPlanner>();
        services.AddSingleton<IFileDeletionProvider, WindowsFileDeletionProvider>();
        services.AddSingleton<CleanupAuditLogger>();
        services.AddSingleton<ICleanupExecutor, CleanupExecutor>();
        services.AddSingleton<CleanupExecutionCoordinator>();

        return services;
    }
}
