using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;

namespace ClearDrive.Infrastructure.Cleanup.Targets;

/// <summary>
/// Resolves the current user's LocalApplicationData\CrashDumps folder only.
/// Never scans Windows Error Reporting databases or ProgramData.
/// </summary>
public sealed class UserCrashDumpTargetProvider : ICleanupTargetProvider
{
    private readonly IPathSafetyValidator _pathValidator;
    private readonly Func<string> _localAppDataResolver;

    public UserCrashDumpTargetProvider(
        IPathSafetyValidator pathValidator,
        Func<string>? localAppDataResolver = null)
    {
        _pathValidator = pathValidator ?? throw new ArgumentNullException(nameof(pathValidator));
        _localAppDataResolver = localAppDataResolver
            ?? (() => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
    }

    public CleanupCategory Category => CleanupCategory.CrashDumps;

    public bool IsSupportedInCurrentPhase => true;

    public IReadOnlyList<CleanupTarget> ResolveTargets(int minimumFileAgeDays, int maximumDirectoryDepth)
    {
        string localAppData = _localAppDataResolver();
        if (string.IsNullOrWhiteSpace(localAppData))
        {
            return
            [
                BuildUnavailableTarget(minimumFileAgeDays, maximumDirectoryDepth, CleanupTargetStatus.Unavailable, "LocalApplicationData could not be resolved.")
            ];
        }

        string crashDumpsPath = Path.Combine(localAppData, "CrashDumps");
        var validation = _pathValidator.ValidateTargetRoot(crashDumpsPath);

        return
        [
            new CleanupTarget(
                targetId: "user-crash-dumps",
                displayName: "User Crash Dumps",
                category: Category,
                rootPath: validation.CanonicalPath,
                driveId: validation.DriveId,
                isEnabled: true,
                isAvailable: validation.IsValid,
                minimumFileAgeDays: minimumFileAgeDays,
                maximumDirectoryDepth: Math.Min(maximumDirectoryDepth, 4),
                filePatterns: ["*.dmp"],
                description: "Current user's LocalApplicationData\\CrashDumps diagnostic dump files.",
                targetStatus: validation.IsValid ? CleanupTargetStatus.Available : validation.FailureStatus,
                statusReason: validation.Reason)
        ];
    }

    private CleanupTarget BuildUnavailableTarget(
        int minAgeDays,
        int maxDepth,
        CleanupTargetStatus status,
        string reason) =>
        new(
            targetId: "user-crash-dumps",
            displayName: "User Crash Dumps",
            category: Category,
            rootPath: string.Empty,
            driveId: string.Empty,
            isEnabled: true,
            isAvailable: false,
            minimumFileAgeDays: minAgeDays,
            maximumDirectoryDepth: Math.Min(maxDepth, 4),
            filePatterns: ["*.dmp"],
            description: "Current user's LocalApplicationData\\CrashDumps diagnostic dump files.",
            targetStatus: status,
            statusReason: reason);
}
