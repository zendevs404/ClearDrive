using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;

namespace ClearDrive.Core.Interfaces;

/// <summary>
/// Resolves approved, category-specific scanning target directories without guessing arbitrary paths.
/// </summary>
public interface ICleanupTargetProvider
{
    CleanupCategory Category { get; }

    bool IsSupportedInCurrentPhase { get; }

    IReadOnlyList<CleanupTarget> ResolveTargets(
        int minimumFileAgeDays,
        int maximumDirectoryDepth);
}
