using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;

namespace ClearDrive.Infrastructure.Cleanup.Targets;

/// <summary>
/// Central registry resolving, validating, deduplicating, and drive-scoping all approved
/// Phase 3 cleanup scanning roots. Never accepts arbitrary unreviewed paths.
/// </summary>
public sealed class CleanupTargetRegistry
{
    private readonly IReadOnlyList<ICleanupTargetProvider> _providers;

    public CleanupTargetRegistry(IEnumerable<ICleanupTargetProvider> providers)
    {
        ArgumentNullException.ThrowIfNull(providers);
        _providers = providers.ToArray();
    }

    public IReadOnlySet<CleanupCategory> SupportedCategories =>
        new HashSet<CleanupCategory>(_providers.Where(p => p.IsSupportedInCurrentPhase).Select(p => p.Category));

    /// <summary>
    /// Resolves targets for the requested categories and selected drives, deduplicating canonical
    /// paths case-insensitively and clearly reporting unavailable or off-drive targets.
    /// </summary>
    public IReadOnlyList<CleanupTarget> ResolveForRequest(ScanRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var selectedDrives = new HashSet<string>(
            request.SelectedDriveIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(DriveSnapshot.NormalizeRootPath),
            StringComparer.OrdinalIgnoreCase);

        var requestedCategories = new HashSet<CleanupCategory>(request.SelectedCategories);
        var providerByCategory = _providers.ToDictionary(p => p.Category);

        var resolvedTargets = new List<CleanupTarget>();
        var seenCanonicalPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (CleanupCategory category in requestedCategories)
        {
            if (!providerByCategory.TryGetValue(category, out ICleanupTargetProvider? provider) ||
                !provider.IsSupportedInCurrentPhase)
            {
                resolvedTargets.Add(new CleanupTarget(
                    targetId: $"unsupported-{category.ToString().ToLowerInvariant()}",
                    displayName: category.ToString(),
                    category: category,
                    rootPath: string.Empty,
                    driveId: string.Empty,
                    isEnabled: false,
                    isAvailable: false,
                    minimumFileAgeDays: request.MinimumFileAgeDays,
                    maximumDirectoryDepth: request.MaximumDirectoryDepth,
                    filePatterns: ["*"],
                    description: "Not supported in Phase 3 temporary file scanning.",
                    targetStatus: CleanupTargetStatus.UnsupportedInPhase,
                    statusReason: $"{category} scanning is scheduled for a future phase."));
                continue;
            }

            IReadOnlyList<CleanupTarget> rawTargets = provider.ResolveTargets(
                request.MinimumFileAgeDays,
                request.MaximumDirectoryDepth);

            foreach (CleanupTarget target in rawTargets)
            {
                if (!target.IsAvailable)
                {
                    resolvedTargets.Add(target);
                    continue;
                }

                // Deduplicate canonical root paths globally so the same directory is never double-scanned.
                if (!seenCanonicalPaths.Add(target.RootPath))
                {
                    continue;
                }

                // Enforce Phase 2 selected-drive scope.
                if (selectedDrives.Count > 0 && !selectedDrives.Contains(target.DriveId))
                {
                    resolvedTargets.Add(new CleanupTarget(
                        targetId: target.TargetId,
                        displayName: target.DisplayName,
                        category: target.Category,
                        rootPath: target.RootPath,
                        driveId: target.DriveId,
                        isEnabled: target.IsEnabled,
                        isAvailable: false,
                        minimumFileAgeDays: target.MinimumFileAgeDays,
                        maximumDirectoryDepth: target.MaximumDirectoryDepth,
                        filePatterns: target.FilePatterns,
                        description: target.Description,
                        targetStatus: CleanupTargetStatus.NotOnSelectedDrive,
                        statusReason: $"Target resides on {target.DriveId}, which is not in the selected drive scope."));
                    continue;
                }

                resolvedTargets.Add(target);
            }
        }

        return resolvedTargets;
    }
}
