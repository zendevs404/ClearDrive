using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;

namespace ClearDrive.Infrastructure.Cleanup.Targets;

/// <summary>
/// Explicit, reviewed allowlist entry for an application-specific temporary cache directory.
/// Never represents a browser profile, credential store, database, or configuration root.
/// </summary>
public sealed record RegisteredApplicationCacheTarget(
    string TargetId,
    string DisplayName,
    string Description,
    Func<string?> DirectoryResolver,
    IReadOnlyList<string>? FilePatterns = null,
    int MaximumDepth = 4);

/// <summary>
/// Extensible provider for explicitly reviewed application-specific temporary cache directories.
/// Starts with no guessed paths; reports cleanly when no registered application cache directories
/// are present on the machine.
/// </summary>
public sealed class ApplicationCacheTargetProvider : ICleanupTargetProvider
{
    private readonly IPathSafetyValidator _pathValidator;
    private readonly IReadOnlyList<RegisteredApplicationCacheTarget> _registeredTargets;

    public ApplicationCacheTargetProvider(
        IPathSafetyValidator pathValidator,
        IEnumerable<RegisteredApplicationCacheTarget>? registeredTargets = null)
    {
        _pathValidator = pathValidator ?? throw new ArgumentNullException(nameof(pathValidator));
        _registeredTargets = registeredTargets?.ToArray() ?? Array.Empty<RegisteredApplicationCacheTarget>();
    }

    public CleanupCategory Category => CleanupCategory.ApplicationCache;

    public bool IsSupportedInCurrentPhase => true;

    public IReadOnlyList<CleanupTarget> ResolveTargets(int minimumFileAgeDays, int maximumDirectoryDepth)
    {
        if (_registeredTargets.Count == 0)
        {
            return
            [
                new CleanupTarget(
                    targetId: "app-cache-registry",
                    displayName: "Application Temporary Cache",
                    category: Category,
                    rootPath: string.Empty,
                    driveId: string.Empty,
                    isEnabled: true,
                    isAvailable: false,
                    minimumFileAgeDays: minimumFileAgeDays,
                    maximumDirectoryDepth: 0,
                    filePatterns: ["*"],
                    description: "Extensible allowlist for explicitly reviewed application temporary caches.",
                    targetStatus: CleanupTargetStatus.Unavailable,
                    statusReason: "No explicitly approved application cache targets are registered in Phase 3 (arbitrary AppData scanning is prohibited).")
            ];
        }

        var results = new List<CleanupTarget>(_registeredTargets.Count);
        foreach (RegisteredApplicationCacheTarget entry in _registeredTargets)
        {
            string? resolved = entry.DirectoryResolver();
            var validation = _pathValidator.ValidateTargetRoot(resolved);

            results.Add(new CleanupTarget(
                targetId: entry.TargetId,
                displayName: entry.DisplayName,
                category: Category,
                rootPath: validation.CanonicalPath,
                driveId: validation.DriveId,
                isEnabled: true,
                isAvailable: validation.IsValid,
                minimumFileAgeDays: minimumFileAgeDays,
                maximumDirectoryDepth: Math.Min(maximumDirectoryDepth, entry.MaximumDepth),
                filePatterns: entry.FilePatterns ?? ["*"],
                description: entry.Description,
                targetStatus: validation.IsValid ? CleanupTargetStatus.Available : validation.FailureStatus,
                statusReason: validation.Reason));
        }

        return results;
    }
}
