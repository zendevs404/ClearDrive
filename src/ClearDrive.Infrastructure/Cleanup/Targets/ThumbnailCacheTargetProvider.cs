using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;

namespace ClearDrive.Infrastructure.Cleanup.Targets;

/// <summary>
/// Isolated provider for the documented Windows Explorer thumbnail cache location
/// (<c>LocalApplicationData\Microsoft\Windows\Explorer</c>), strictly matching only
/// <c>thumbcache_*.db</c> files so icon caches and unrelated Explorer files are never included.
/// </summary>
public sealed class ThumbnailCacheTargetProvider : ICleanupTargetProvider
{
    private readonly IPathSafetyValidator _pathValidator;
    private readonly Func<string> _localAppDataResolver;

    public ThumbnailCacheTargetProvider(
        IPathSafetyValidator pathValidator,
        Func<string>? localAppDataResolver = null)
    {
        _pathValidator = pathValidator ?? throw new ArgumentNullException(nameof(pathValidator));
        _localAppDataResolver = localAppDataResolver
            ?? (() => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
    }

    public CleanupCategory Category => CleanupCategory.ThumbnailCache;

    public bool IsSupportedInCurrentPhase => true;

    public IReadOnlyList<CleanupTarget> ResolveTargets(int minimumFileAgeDays, int maximumDirectoryDepth)
    {
        string localAppData = _localAppDataResolver();
        if (string.IsNullOrWhiteSpace(localAppData))
        {
            return
            [
                new CleanupTarget(
                    targetId: "windows-thumbnail-cache",
                    displayName: "Windows Explorer Thumbnail Cache",
                    category: Category,
                    rootPath: string.Empty,
                    driveId: string.Empty,
                    isEnabled: true,
                    isAvailable: false,
                    minimumFileAgeDays: minimumFileAgeDays,
                    maximumDirectoryDepth: 0,
                    filePatterns: ["thumbcache_*.db"],
                    description: "Windows Explorer thumbnail database files (thumbcache_*.db only).",
                    targetStatus: CleanupTargetStatus.Unavailable,
                    statusReason: "LocalApplicationData could not be resolved.")
            ];
        }

        string explorerCacheDir = Path.Combine(localAppData, "Microsoft", "Windows", "Explorer");
        var validation = _pathValidator.ValidateTargetRoot(explorerCacheDir);

        return
        [
            new CleanupTarget(
                targetId: "windows-thumbnail-cache",
                displayName: "Windows Explorer Thumbnail Cache",
                category: Category,
                rootPath: validation.CanonicalPath,
                driveId: validation.DriveId,
                isEnabled: true,
                isAvailable: validation.IsValid,
                minimumFileAgeDays: minimumFileAgeDays,
                // Top-level Explorer directory only; never traverse subdirectories and only match thumbcache_*.db
                maximumDirectoryDepth: 0,
                filePatterns: ["thumbcache_*.db"],
                description: "Windows Explorer thumbnail database files (thumbcache_*.db only; excludes iconcache_*.db).",
                targetStatus: validation.IsValid ? CleanupTargetStatus.Available : validation.FailureStatus,
                statusReason: validation.Reason)
        ];
    }
}
