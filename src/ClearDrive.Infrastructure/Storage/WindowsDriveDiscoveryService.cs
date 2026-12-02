using System.Diagnostics;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;
using ClearDrive.Core.Options;

namespace ClearDrive.Infrastructure.Storage;

/// <summary>
/// Discovers eligible mounted Windows logical volumes using <see cref="ISystemDriveProvider"/>,
/// offloads synchronous OS enumeration onto a background thread, isolates per-drive failures,
/// and produces immutable <see cref="DriveSnapshot"/> objects.
/// </summary>
public sealed class WindowsDriveDiscoveryService : IDriveDiscoveryService
{
    private readonly ISystemDriveProvider _systemDriveProvider;
    private readonly DriveEligibilityPolicy _eligibilityPolicy;

    public WindowsDriveDiscoveryService(
        ISystemDriveProvider systemDriveProvider,
        DriveEligibilityPolicy eligibilityPolicy)
    {
        _systemDriveProvider = systemDriveProvider ?? throw new ArgumentNullException(nameof(systemDriveProvider));
        _eligibilityPolicy = eligibilityPolicy ?? throw new ArgumentNullException(nameof(eligibilityPolicy));
    }

    public async Task<IReadOnlyList<DriveSnapshot>> GetDrivesAsync(
        DriveScopeOptions options,
        CancellationToken cancellationToken = default)
    {
        DriveDiscoveryResult result = await DiscoverAsync(options, cancellationToken).ConfigureAwait(false);
        return result.Drives;
    }

    public Task<DriveDiscoveryResult> DiscoverAsync(
        DriveScopeOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        cancellationToken.ThrowIfCancellationRequested();

        // Offload synchronous OS DriveInfo queries to a background thread so the UI thread stays responsive.
        return Task.Run(() => DiscoverInternal(options, cancellationToken), cancellationToken);
    }

    private DriveDiscoveryResult DiscoverInternal(DriveScopeOptions options, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<SystemDriveProbe> probes = _systemDriveProvider.EnumerateDrives(cancellationToken);
        var discovered = new List<DriveSnapshot>(probes.Count);
        var skipped = new List<SkippedDriveInfo>();
        var seenRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (SystemDriveProbe probe in probes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                (bool isEligible, string normalizedRoot, SkippedDriveInfo? skippedInfo) =
                    _eligibilityPolicy.Evaluate(probe, options, seenRoots);

                if (!isEligible)
                {
                    if (skippedInfo is not null)
                    {
                        skipped.Add(skippedInfo);
                    }

                    continue;
                }

                string displayName = DriveSnapshot.FormatDisplayName(
                    probe.VolumeLabel,
                    probe.DriveKind,
                    normalizedRoot);

                var snapshot = new DriveSnapshot(
                    driveId: normalizedRoot,
                    displayName: displayName,
                    rootPath: normalizedRoot,
                    driveKind: probe.DriveKind,
                    fileSystem: probe.FileSystem ?? "Unknown",
                    totalSizeBytes: probe.TotalSizeBytes,
                    totalFreeSpaceBytes: probe.TotalFreeSpaceBytes,
                    availableFreeSpaceBytes: probe.AvailableFreeSpaceBytes,
                    isReady: probe.IsReady);

                discovered.Add(snapshot);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                string failedRoot = string.IsNullOrWhiteSpace(probe.RootPath) ? probe.Name : probe.RootPath;
                Debug.WriteLine($"[ClearDrive] Failed mapping drive '{failedRoot}': {ex.GetType().Name} - {ex.Message}");
                skipped.Add(new SkippedDriveInfo(
                    RootPath: string.IsNullOrWhiteSpace(failedRoot) ? "(unknown)" : DriveSnapshot.NormalizeRootPath(failedRoot),
                    DriveKind: probe.DriveKind,
                    Reason: "Volume metadata could not be processed safely.",
                    IsError: true));
            }
        }

        discovered.Sort(static (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.RootPath, b.RootPath));

        return new DriveDiscoveryResult(
            drives: discovered,
            skippedDrives: skipped,
            completedAtUtc: DateTimeOffset.UtcNow);
    }
}
