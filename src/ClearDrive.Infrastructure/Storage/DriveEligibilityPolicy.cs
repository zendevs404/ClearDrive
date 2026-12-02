using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;
using ClearDrive.Core.Options;

namespace ClearDrive.Infrastructure.Storage;

/// <summary>
/// Evaluates raw probed logical volumes against <see cref="DriveScopeOptions"/>,
/// readiness checks, metadata integrity bounds, and normalized root deduplication.
/// </summary>
public sealed class DriveEligibilityPolicy
{
    public (bool IsEligible, string NormalizedRoot, SkippedDriveInfo? Skipped) Evaluate(
        SystemDriveProbe probe,
        DriveScopeOptions options,
        ISet<string> seenNormalizedRoots)
    {
        ArgumentNullException.ThrowIfNull(probe);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(seenNormalizedRoots);

        string candidateRoot = !string.IsNullOrWhiteSpace(probe.RootPath)
            ? probe.RootPath
            : probe.Name;

        if (string.IsNullOrWhiteSpace(candidateRoot))
        {
            return (false, string.Empty, new SkippedDriveInfo(
                RootPath: "(unknown)",
                DriveKind: probe.DriveKind,
                Reason: "Drive did not expose a valid logical root path.",
                IsError: true));
        }

        string normalizedRoot = DriveSnapshot.NormalizeRootPath(candidateRoot);

        if (!string.IsNullOrWhiteSpace(probe.ProbeErrorMessage))
        {
            return (false, normalizedRoot, new SkippedDriveInfo(
                RootPath: normalizedRoot,
                DriveKind: probe.DriveKind,
                Reason: probe.ProbeErrorMessage,
                IsError: true));
        }

        if (!options.IsDriveKindEligible(probe.DriveKind))
        {
            return (false, normalizedRoot, new SkippedDriveInfo(
                RootPath: normalizedRoot,
                DriveKind: probe.DriveKind,
                Reason: $"Excluded by drive scope ({probe.DriveKind}).",
                IsError: false));
        }

        if (!probe.IsReady)
        {
            return (false, normalizedRoot, new SkippedDriveInfo(
                RootPath: normalizedRoot,
                DriveKind: probe.DriveKind,
                Reason: "Volume is not ready or has no readable media.",
                IsError: false));
        }

        if (!seenNormalizedRoots.Add(normalizedRoot))
        {
            return (false, normalizedRoot, new SkippedDriveInfo(
                RootPath: normalizedRoot,
                DriveKind: probe.DriveKind,
                Reason: "Duplicate normalized drive root skipped.",
                IsError: false));
        }

        if (probe.TotalSizeBytes < 0 ||
            probe.TotalFreeSpaceBytes < 0 ||
            probe.AvailableFreeSpaceBytes < 0 ||
            probe.TotalFreeSpaceBytes > probe.TotalSizeBytes ||
            probe.AvailableFreeSpaceBytes > probe.TotalSizeBytes)
        {
            return (false, normalizedRoot, new SkippedDriveInfo(
                RootPath: normalizedRoot,
                DriveKind: probe.DriveKind,
                Reason: "Volume reported invalid capacity metadata.",
                IsError: true));
        }

        return (true, normalizedRoot, null);
    }
}
